# TASK-V18 — Thuật toán kiểm tra vị trí Hộ chiếu (backend + lấy GPS phía client)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 (làm song song được ngay sau V01) |
| Phụ thuộc | V01 |
| Effort | H |
| Xử lý | N-04 (🔴), N-05, N-06 |

## 1. Lỗi hiện tại (đã đọc code — `Application/Services/CheckinService.cs` bước 2)
| # | Lỗi | Hậu quả |
|---|---|---|
| 1 | `EffectiveRadius = c.Radius + ceil(accuracyMeters)`, `accuracyMeters` do CLIENT gửi, không giới hạn | Gửi `accuracyMeters = 100000` ⇒ check-in được mọi điểm từ bất cứ đâu (gian lận XP/tem) |
| 2 | `accuracyMeters` có thể null/âm/NaN | Null ⇒ dùng bán kính trần (khó check-in trong nhà); âm ⇒ THU HẸP bán kính |
| 3 | `nearby` dùng bán kính cứng 100 m, check-in dùng bán kính từng điểm (80–500 m) | Danh sách "gần bạn" và kết quả check-in mâu thuẫn |
| 4 | Client lấy vị trí `enableHighAccuracy:false`, `maximumAge:30000` | Có thể gửi vị trí cũ 30 s hoặc vị trí theo trạm/wifi sai hàng trăm mét ⇒ báo "quá xa" oan |
| 5 | Không kiểm tra di chuyển bất khả thi | Giả lập GPS nhảy Hà Nội → TP.HCM trong 1 phút vẫn được |
| 6 | Toạ độ `(0,0)` (lỗi phổ biến của thiết bị/giả lập) được chấp nhận như toạ độ hợp lệ | Lỗi khó hiểu |
| 7 | Thông báo lỗi tiếng Anh chứa tên điểm, ghép chuỗi trong service; frontend so khớp chuỗi tiếng Anh của trình duyệt để phân loại lỗi GPS | Không song ngữ, dễ vỡ |

## 2. Thuật toán mới (nguồn sự thật — test phải bám đúng)
Hằng số (thêm vào `Domain/Constants/GamificationConstants.cs`):
```csharp
public const double MaxAccuracyBufferMeters = 50;        // đệm tối đa cộng vào bán kính
public const double MaxAcceptableAccuracyMeters = 150;   // kém hơn ⇒ từ chối, yêu cầu thử lại
public const double MaxPlausibleSpeedMps = 300_000.0 / 3600; // 300 km/h
public const double SpeedCheckMinDistanceMeters = 1_000; // dưới 1 km không xét tốc độ (nhiễu GPS)
```
Các bước `ProcessGamificationCheckinAsync`:
```
1. Kiểm toạ độ: lat ∈ [-90,90], lng ∈ [-180,180], KHÔNG đồng thời |lat|<0.0001 && |lng|<0.0001  ⇒ sai: INVALID_COORDS
2. accuracy = accuracyMeters; null / NaN / ≤ 0 ⇒ INVALID_COORDS (client mới luôn gửi; client cũ thiếu ⇒ yêu cầu cập nhật)
   accuracy > 150 ⇒ GPS_INACCURATE, details { accuracyMeters = round(accuracy) }
3. buffer = min(accuracy, 50)
4. Ứng viên:
   - có checkpointId ⇒ chỉ checkpoint đó (không active/không tồn tại ⇒ OUT_OF_RANGE không details)
   - không ⇒ mọi checkpoint active
   d = haversine(user, cp); effective = cp.Radius + buffer
   chọn cp có d ≤ effective, d nhỏ nhất; không có ⇒ OUT_OF_RANGE, details { distanceMeters = round(d của cp gần nhất/cp chỉ định), radiusMeters = cp.Radius }
5. Chống di chuyển bất khả thi:
   last = lần check-in GPS gần nhất của traveler (CheckinRecord có toạ độ)
   nếu last != null: dist = haversine(last, user); dt = max(1, (now - last.CheckinAt).TotalSeconds)
   nếu dist ≥ 1000 && dist / dt > MaxPlausibleSpeedMps ⇒ MOVING_TOO_FAST (log Warning "Implausible movement for traveler {Id}: {Km} km in {Sec}s" — KHÔNG log toạ độ)
6. (giữ nguyên) tính XP, tem, ghi CheckinRecord — bước 3–10 cũ không đổi
```
Ghi chú thiết kế (ghi vào comment đầu class): đây là kiểm tra hợp lý phía server, KHÔNG chống được giả lập GPS tinh vi (đúng giới hạn của web app); mục tiêu là chặn gian lận rẻ tiền và không phạt oan người thật.

## 3. Phạm vi file
SỬA backend
- `backend/Domain/Constants/GamificationConstants.cs`
- `backend/Application/Services/CheckinService.cs` (bước 1–2 theo mục 2; xoá hằng `MaxCheckinRadiusMeters` không dùng)
- `backend/Application/Interfaces/Services/ICheckinService.cs` (kết quả lỗi thêm `ErrorDetails` kiểu `IReadOnlyDictionary<string, object>?`)
- `backend/Application/Interfaces/Repositories/ICheckinRecordRepository.cs` + `backend/Infrastructure/Repositories/CheckinRecordRepository.cs` (+ `Task<CheckinRecord?> GetLastGpsCheckinAsync(Guid travelerId, CancellationToken ct)` — bản ghi mới nhất có toạ độ khác 0)
- `backend/WebApi/Controllers/GamificationController.cs`: (a) checkin thất bại ⇒ `throw new AppException(code, status, safeMessage, result.ErrorDetails)` với bảng status: INVALID_COORDS 400, GPS_INACCURATE 422, OUT_OF_RANGE 404, MOVING_TOO_FAST 422, ALREADY_COMPLETED 409, NO_XP_AVAILABLE 409, khác 500;
  (b) `nearby` nhận thêm `accuracy` (tuỳ chọn, mặc định 50) và lọc `d ≤ cp.Radius + min(accuracy,50)` thay cho 100 m cứng.
- `backend/Application.Tests/Services/CheckinServiceTests.cs` (fake `FakeCheckinRecords` thêm `GetLastGpsCheckinAsync` + test mới)
- `backend/Application/DTOs/Gamification/GamificationCheckinRequest.cs` — giữ `double? AccuracyMeters` (validate ở service để trả đúng mã lỗi)
SỬA frontend
- `frontend/src/lib/geolocation.ts` (GHI ĐÈ: hàm mới mục 4; giữ `haversineDistance` export)
- `frontend/src/components/PassportView.tsx` (CHỈ `handleCheckin` + hiển thị trạng thái định vị)
- `frontend/src/lib/api.ts` (`getNearbyCheckpoints(lat, lng, accuracy?)`)
- `frontend/src/lib/locales/vi.ts`, `en.ts` (nhóm `geo`)
TẠO
- `frontend/src/lib/__tests__/geolocation.test.ts`

## 4. Client: lấy vị trí tốt nhất
```ts
export type GeoErrorCode = 'denied' | 'unavailable' | 'timeout' | 'unsupported';
export interface GeoFix { latitude: number; longitude: number; accuracy: number; timestamp: number }
export type GeoResult = { ok: true; fix: GeoFix } | { ok: false; code: GeoErrorCode };

/**
 * Theo dõi GPS độ chính xác cao trong tối đa `timeoutMs`, trả ngay khi accuracy ≤ targetAccuracy,
 * hết giờ thì trả bản đo tốt nhất đã có. Không có bản đo nào ⇒ thử 1 lần độ chính xác thường (10 s).
 * KHÔNG dùng vị trí cache (maximumAge 0).
 */
export function getBestPosition(opts: { timeoutMs?: number; targetAccuracy?: number; onProgress?: (fix: GeoFix) => void } = {}): Promise<GeoResult>
```
Triển khai:
- Không có `navigator.geolocation` ⇒ `{ ok:false, code:'unsupported' }`.
- `watchPosition(success, error, { enableHighAccuracy: true, maximumAge: 0, timeout: timeoutMs })`; giữ `best` (accuracy nhỏ nhất); mỗi lần gọi `onProgress(best)`; `best.accuracy ≤ target` (mặc định 30) ⇒ kết thúc.
- Timer `timeoutMs` (mặc định 12.000) ⇒ có `best` ⇒ trả `best`; không ⇒ fallback `getCurrentPosition({ enableHighAccuracy:false, maximumAge:0, timeout:10000 })`.
- `error.code` 1 ⇒ `denied` (kết thúc ngay, không fallback); 2 ⇒ `unavailable`; 3 ⇒ `timeout`.
- LUÔN `clearWatch` + `clearTimeout` khi kết thúc (kể cả lỗi). Chỉ resolve 1 lần.
- Giữ hook `useGeolocation` cũ nếu file khác còn dùng (grep) — cho nó gọi lại `getBestPosition` bên trong.

PassportView `handleCheckin`:
1. Trạng thái nút: "Đang xác định vị trí… ±{acc} m" (cập nhật qua `onProgress`).
2. `!ok` ⇒ thông báo theo `geo.<code>` (KHÔNG so khớp chuỗi tiếng Anh nữa).
3. `fix.accuracy > 150` ⇒ hiện `errors.GPS_INACCURATE` + nút "Thử lại" — không gọi server.
4. Gọi `gamificationApi.checkin({ latitude, longitude, accuracyMeters: Math.round(fix.accuracy), checkpointId })`.
5. Lỗi ⇒ `userMessage(err, t)` (V02 đã có câu OUT_OF_RANGE kèm khoảng cách).

Bản dịch `geo`: `locating` "Đang xác định vị trí… ±{acc} m"/"Finding your location… ±{acc} m" · `denied` "Bạn đã chặn quyền vị trí. Hãy bật lại trong cài đặt trình duyệt."/"Location access is blocked. Please allow it in your browser settings." ·
`unavailable` "Không lấy được vị trí. Bật GPS/Wi-Fi rồi thử lại."/"Can't get your location. Turn on GPS/Wi-Fi and try again." · `timeout` "Lấy vị trí quá lâu. Hãy ra chỗ thoáng và thử lại."/"Locating took too long. Step outside and try again." ·
`unsupported` "Thiết bị không hỗ trợ định vị."/"This device doesn't support location." · `retry` "Thử lại"/"Try again". Xoá các key `passportUi.gps*` không còn dùng.

## 5. Test
**`CheckinServiceTests`** (thêm; checkpoint mẫu Radius = 100 tại `Lat,Lng`; dùng hàm phụ dịch điểm theo mét về phía bắc: `lat + meters / 111_194.93m` (= 6.371.000 × π / 180, khớp bán kính Trái Đất trong `GeoCoordinate`)):
| Tên | Đầu vào | Kỳ vọng |
|---|---|---|
| `HugeAccuracy_IsRejected_NotAccepted` (N-04) | cách 900 m, accuracy 100000 | `GPS_INACCURATE` |
| `NullAccuracy_Invalid` | accuracy null | `INVALID_COORDS` |
| `NegativeAccuracy_Invalid` | −5 | `INVALID_COORDS` |
| `ZeroZero_Invalid` | (0,0) | `INVALID_COORDS` |
| `WithinRadiusPlusBuffer_Succeeds` | cách 139 m, acc 40 | thành công |
| `JustOutside_OutOfRange_WithDetails` | cách 141 m, acc 40 | `OUT_OF_RANGE`, details distance≈141, radius 100 |
| `BufferIsCapped` | cách 155 m, acc 120 | `OUT_OF_RANGE` (đệm chỉ 50) |
| `OnBoundary_Succeeds` | cách 149,5 m, acc 50 (tránh sai số dấu phẩy động đúng 150) | thành công |
| `ChosenCheckpoint_IsUsed` | 2 điểm, chọn điểm xa hơn nhưng vẫn trong bán kính | kết quả là điểm được chọn |
| `NearestWins_WhenNoneChosen` | 2 điểm chồng bán kính | điểm gần hơn |
| `TeleportFar_Rejected` | lần trước 600 s trước ở cách 100 km | `MOVING_TOO_FAST` |
| `ShortJitter_Allowed` | lần trước 1 s trước cách 500 m | không bị chặn tốc độ |
| `NormalTravel_Allowed` | lần trước 30 phút trước cách 5 km | không bị chặn |
Test cũ phải vẫn xanh (cập nhật chỗ gọi nếu trước đây truyền accuracy null — truyền 20).
**`geolocation.test.ts`** (mock `navigator.geolocation` với `watchPosition`/`clearWatch`/`getCurrentPosition`, `jest.useFakeTimers()`):
nhận 3 bản đo 80→45→20 ⇒ trả bản 20 ngay; chỉ có 80, 60 rồi hết giờ ⇒ trả 60; error code 1 ⇒ `denied` và không gọi fallback; không bản đo + timeout ⇒ gọi fallback; luôn `clearWatch`.

## 6. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| `cd backend && dotnet test Application.Tests` | PASS |
| `curl` check-in với `accuracyMeters: 100000` ở toạ độ xa (dùng cookie khách) | 422 `GPS_INACCURATE` |
| `cd frontend && npx tsc --noEmit && npm test -- geolocation && npm run build` | PASS |
| Thủ công trên điện thoại ở 1 điểm thật (hoặc Chrome DevTools → Sensors → Location tuỳ chỉnh) | check-in thành công; đặt vị trí cách 2 km ⇒ thấy "Bạn đang ở cách điểm này khoảng 2000 m…" đúng ngôn ngữ |

## 7. Commit
`fix(passport): V18 thuật toán kiểm tra vị trí an toàn (giới hạn đệm độ chính xác, chặn di chuyển bất khả thi, đồng bộ nearby) và lấy GPS chính xác hơn`
