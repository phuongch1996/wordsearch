# AdMob cho Word Trail

APK hiện tại dùng App ID mẫu của Google cho Android. Cấu hình local đặt `testAds=false` để game dùng ad unit ID từ Firebase Remote Config. Template có sẵn các ad unit ID test của Google. Cấu hình đi kèm bật banner dưới màn hình và nút xem video nhận 25 xu trong Shop khi ad unit ID đã có. Để thử các định dạng khác, bật khóa tương ứng trong Firebase Remote Config rồi mở lại game.

| Định dạng | Vị trí và điều kiện |
| --- | --- |
| Banner | Đáy màn hình trong vùng dành cho quảng cáo. Kiểu 2 dùng adaptive; dùng banner cố định khi adaptive quá cao và ẩn khi cả hai đều không đủ chỗ. |
| App Open | Màn loading lúc mở game hoặc khi quay lại game, tùy cờ. Giới hạn thời gian đợi ở lần mở game để người chơi vẫn vào được nếu SDK hoặc quảng cáo chậm. |
| Interstitial | Khi rời popup thắng của màn chính, theo số màn hoặc thời gian giữa các lượt. Nếu chưa có quảng cáo, game tiếp tục ngay. |
| Rewarded | Nút xem video trong Shop. Chỉ cộng xu khi AdMob xác nhận hoàn thành. |
| MREC và Native | Vùng dành riêng trong popup Shop khi cuộn đến nơi. Nếu MREC không có quảng cáo, có thể dùng Native Overlay nếu đã bật. |
| Collapsible | Vị trí banner đáy khi chuyển màn hoặc đóng popup, sau thời gian chờ đã cấu hình. |

Để dùng cấu hình phát hành, đăng ký Android app `com.vik.wordsearch` trong AdMob và thay App ID mẫu ở **Assets → Google Mobile Ads → Settings**. Điền ad unit ID thật vào `WordTrailAds.json` hoặc Remote Config. Đặt `testAds` thành `false` trong file local khi đóng gói bản phát hành. Cấu hình Remote Config không thể tắt chế độ test của APK.

Firebase Unity SDK 14.2.0 dùng `Assets/google-services.json` của app `com.vik.wordsearch`. Nhập [mẫu tham số](WordTrail-Ads-RemoteConfig.json) vào Remote Config khi cần chỉnh các định dạng từ Firebase Console. Lần mở đầu tiên sau khi tắt ID test tích hợp sẵn, game yêu cầu lấy cấu hình mới. Những lần sau có thể dùng cache tối đa 30 phút. Các khóa chưa được đặt trên Firebase dùng giá trị trong `WordTrailAds.json`.

Trong Firebase Console, mở **Remote Config → Parameters → ⋮ → Publish from a file** và chọn template JSON. Kiểm tra kết quả xác thực trước khi bấm **Publish**. Nếu dự án đã có tham số khác, tải template đang dùng và thêm nhóm **Word Trail AdMob** vào file đó trước khi publish. Firebase thay toàn bộ template khi publish từ file. [Tài liệu Firebase](https://firebase.google.com/docs/remote-config/templates/client#publish_the_remote_config_template)

`ads_inter_ad_break_show` và `ads_reward_show` là công tắc riêng cho ad break và rewarded. Tính năng No Ads sử dụng trạng thái `TrailProfile.noAds` để lọc quảng cáo tự động. Gói mua No Ads trong Shop hiện vẫn ở trạng thái sắp mở.
