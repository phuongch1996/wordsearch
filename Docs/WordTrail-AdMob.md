# AdMob cho Word Trail

Unity đã cấu hình App ID AdMob cho Android. Với `testAds=false`, game ưu tiên ad unit ID từ Firebase Remote Config và dùng `WordTrailAds.json` khi Firebase thiếu khóa tương ứng. Hai file dùng ID Inter cho cả lúc thắng màn và ad break. Native chờ ad unit ID riêng. Cấu hình đi kèm bật banner dưới màn hình và nút xem video nhận 25 xu trong Shop khi ad unit ID đã có.

| Định dạng | Vị trí và điều kiện |
| --- | --- |
| Banner | Đáy màn hình trong vùng dành cho quảng cáo. Kiểu 2 dùng adaptive; dùng banner cố định khi adaptive quá cao và ẩn khi cả hai đều không đủ chỗ. |
| App Open | Màn loading lúc mở game hoặc khi quay lại game, tùy cờ. Giới hạn thời gian đợi ở lần mở game để người chơi vẫn vào được nếu SDK hoặc quảng cáo chậm. |
| Interstitial | Khi rời popup thắng của màn chính, theo số màn hoặc thời gian giữa các lượt. Nếu chưa có quảng cáo, game tiếp tục ngay. |
| Rewarded | Nút xem video trong Shop. Chỉ cộng xu khi AdMob xác nhận hoàn thành. |
| MREC và Native | Vùng dành riêng trong popup Shop khi cuộn đến nơi. Nếu MREC không có quảng cáo, có thể dùng Native Overlay nếu đã bật. |
| Collapsible | Vị trí banner đáy khi chuyển màn hoặc đóng popup, sau thời gian chờ đã cấu hình. |

App ID Android được đặt ở **Assets → Google Mobile Ads → Settings** và có hiệu lực khi build APK mới. Publish template Firebase đã cập nhật để các ad unit ID từ xa khớp với cấu hình phát hành.

Firebase Unity SDK 14.2.0 dùng `Assets/google-services.json` của app `com.vik.wordsearch`. Nhập [mẫu tham số](WordTrail-Ads-RemoteConfig.json) vào Remote Config khi cần chỉnh các định dạng từ Firebase Console. Lần mở đầu tiên sau khi tắt ID test tích hợp sẵn, game yêu cầu lấy cấu hình mới. Những lần sau có thể dùng cache tối đa 30 phút. Các khóa chưa được đặt trên Firebase dùng giá trị trong `WordTrailAds.json`.

Trong Firebase Console, mở **Remote Config → Parameters → ⋮ → Publish from a file** và chọn template JSON. Kiểm tra kết quả xác thực trước khi bấm **Publish**. Nếu dự án đã có tham số khác, tải template đang dùng và thêm nhóm **Word Trail AdMob** vào file đó trước khi publish. Firebase thay toàn bộ template khi publish từ file. [Tài liệu Firebase](https://firebase.google.com/docs/remote-config/templates/client#publish_the_remote_config_template)

`ads_inter_ad_break_show` và `ads_reward_show` là công tắc riêng cho ad break và rewarded. Gói No Ads trong Shop dùng Google Play Billing và tắt các vị trí quảng cáo tự động. [Cấu hình sản phẩm](WordSearch-IAP.md)

## GDPR và ATT khi mở game

- Android và iOS kiểm tra consent qua Google UMP trên màn loading. Game hiện biểu mẫu khi UMP yêu cầu, rồi mới mở Level 1 hoặc Home. Trong AdMob, publish thông báo **European regulations** cho từng App ID tại **Privacy & messaging**. Khi UMP yêu cầu, mục **Privacy options** trong Settings cho phép cập nhật lựa chọn.
- iOS kiểm tra ATT sau UMP và hiển thị hộp thoại hệ thống nếu quyền tracking chưa được xác định. Trường **User Tracking Usage Description** trong Google Mobile Ads Settings được ghi vào Info.plist lúc export.
- **Assets → Google Mobile Ads → Settings** có App ID riêng cho Android và iOS. UMP dùng App ID của từng nền tảng để tải thông báo đã publish. Các vị trí quảng cáo hiện chạy trên Android.
- Khi mất mạng hoặc bước kiểm tra consent trả lỗi, game vẫn vào được. Android chỉ khởi tạo AdMob sau khi UMP hoàn tất biểu mẫu và cho phép gửi yêu cầu quảng cáo.
