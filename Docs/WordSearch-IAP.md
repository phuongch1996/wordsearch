# Google Play Billing cho Word Search

Package Android `com.vik.wordsearch`. Tạo hai One-time products trong Google Play Console.

| Product ID | Tên hiển thị | Cách game xử lý |
| --- | --- | --- |
| `no_ads_3_hints` | No Ads + 3 Hints | Mua một lần, có thể khôi phục. Tắt quảng cáo tự động và cấp 3 lượt Hint. |
| `coins_1000` | 1,000 Coins | Mua lại được. Mỗi giao dịch cấp 1.000 xu. |

Chọn **Buy** cho cả hai sản phẩm, đặt giá và kích hoạt purchase option. Game đọc giá đã bản địa hóa từ Google Play. Người chơi có thể khôi phục No Ads từ Shop. Giao dịch xu đã cấp được ghi vào dữ liệu chơi cùng số dư trước khi gửi xác nhận cho Google Play.

Game lưu tiến độ và xu trên máy. No Ads có thể khôi phục theo tài khoản Google Play. Xu đã tiêu thụ và số Hint còn lại cần hệ thống lưu đám mây nếu muốn đồng bộ giữa nhiều thiết bị.

Luồng hiện tại nhận trạng thái giao dịch từ SDK Google Play thông qua Unity IAP. Để xác minh giao dịch phía máy chủ và bảo vệ số dư xu ngoài dữ liệu lưu cục bộ, cần thêm backend xác thực giao dịch.
