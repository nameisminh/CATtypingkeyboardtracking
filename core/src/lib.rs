//! Phần Rust của Mèo Gõ Phím (meogo_core.dll, nhúng trong exe, app C# gọi qua P/Invoke).
//! Hiện có một việc: đọc file âm thanh (MP3, OGG Vorbis, WAV, FLAC, M4A/AAC) ra tiếng mono.
//! Thay cho bộ giải mã OGG tự viết (Vorbis.cs) và Media Foundation của Windows.

use std::fs::File;
use std::panic::{catch_unwind, AssertUnwindSafe};
use std::path::PathBuf;

use symphonia::core::audio::SampleBuffer;
use symphonia::core::codecs::{DecoderOptions, CODEC_TYPE_NULL};
use symphonia::core::errors::Error;
use symphonia::core::formats::FormatOptions;
use symphonia::core::io::MediaSourceStream;
use symphonia::core::meta::MetadataOptions;
use symphonia::core::probe::Hint;

/// Phiên bản giao tiếp với C#. Đổi hàm xuất ra thì tăng số này.
#[no_mangle]
pub extern "C" fn meogo_version() -> i32 {
    1
}

/// Đọc file `path` (UTF-16, kết thúc bằng 0) thành tiếng mono f32 (-1..1).
/// Trả về con trỏ tới mảng mẫu, số mẫu ở `out_len`, tần số lấy mẫu ở `out_rate`.
/// Trả về null nếu không đọc được. Mảng phải trả lại bằng `meogo_free`.
///
/// # Safety
/// `path` phải là chuỗi UTF-16 hợp lệ kết thúc bằng 0; `out_len`, `out_rate` phải ghi được.
#[no_mangle]
pub unsafe extern "C" fn meogo_decode(path: *const u16, out_len: *mut i32, out_rate: *mut i32) -> *mut f32 {
    if path.is_null() || out_len.is_null() || out_rate.is_null() {
        return std::ptr::null_mut();
    }
    *out_len = 0;
    *out_rate = 0;
    let mut n = 0;
    while *path.add(n) != 0 {
        n += 1;
    }
    let wide = std::slice::from_raw_parts(path, n);
    let p = PathBuf::from(String::from_utf16_lossy(wide));
    // File hỏng làm thư viện panic thì coi như không đọc được, không để app sập
    let res = catch_unwind(AssertUnwindSafe(|| decode(&p)));
    match res {
        Ok(Some((mono, rate))) if !mono.is_empty() && mono.len() <= i32::MAX as usize => {
            *out_len = mono.len() as i32;
            *out_rate = rate as i32;
            let mut b = mono.into_boxed_slice();
            let ptr = b.as_mut_ptr();
            std::mem::forget(b);
            ptr
        }
        _ => std::ptr::null_mut(),
    }
}

/// Trả lại mảng mà `meogo_decode` đã cấp.
///
/// # Safety
/// `ptr` và `len` phải đúng là cặp do `meogo_decode` trả về, và chỉ trả một lần.
#[no_mangle]
pub unsafe extern "C" fn meogo_free(ptr: *mut f32, len: i32) {
    if ptr.is_null() || len <= 0 {
        return;
    }
    drop(Box::from_raw(std::ptr::slice_from_raw_parts_mut(ptr, len as usize)));
}

/// Giải mã cả file, trộn các kênh thành mono. Không đổi tần số, không chỉnh âm lượng.
fn decode(path: &PathBuf) -> Option<(Vec<f32>, u32)> {
    let file = File::open(path).ok()?;
    let mss = MediaSourceStream::new(Box::new(file), Default::default());
    let mut hint = Hint::new();
    if let Some(ext) = path.extension().and_then(|e| e.to_str()) {
        hint.with_extension(ext);
    }
    let probed = symphonia::default::get_probe()
        .format(&hint, mss, &FormatOptions::default(), &MetadataOptions::default())
        .ok()?;
    let mut format = probed.format;
    let track = format.tracks().iter().find(|t| t.codec_params.codec != CODEC_TYPE_NULL)?;
    let track_id = track.id;
    let mut rate = track.codec_params.sample_rate.unwrap_or(0);
    let mut decoder = symphonia::default::get_codecs()
        .make(&track.codec_params, &DecoderOptions::default())
        .ok()?;

    let mut mono: Vec<f32> = Vec::new();
    let mut buf: Option<SampleBuffer<f32>> = None;
    loop {
        let packet = match format.next_packet() {
            Ok(p) => p,
            Err(Error::IoError(_)) => break, // hết file
            Err(Error::ResetRequired) => break,
            Err(_) => break,
        };
        if packet.track_id() != track_id {
            continue;
        }
        let decoded = match decoder.decode(&packet) {
            Ok(d) => d,
            Err(Error::DecodeError(_)) => continue, // bỏ qua gói hỏng, đọc tiếp
            Err(_) => break,
        };
        let spec = *decoded.spec();
        if rate == 0 {
            rate = spec.rate;
        }
        let ch = spec.channels.count().max(1);
        let need = decoded.capacity() as u64;
        if buf.as_ref().map_or(true, |b| (b.capacity() as u64) < need * ch as u64) {
            buf = Some(SampleBuffer::<f32>::new(need, spec));
        }
        let b = buf.as_mut().unwrap();
        b.copy_interleaved_ref(decoded);
        let s = b.samples();
        mono.reserve(s.len() / ch);
        for frame in s.chunks_exact(ch) {
            mono.push(frame.iter().sum::<f32>() / ch as f32);
        }
    }
    if mono.is_empty() || rate == 0 {
        return None;
    }
    Some((mono, rate))
}
