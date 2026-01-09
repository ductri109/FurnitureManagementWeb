// Cấu hình kết nối SignalR
let connection = new signalR.HubConnectionBuilder()
    .withUrl("/chathub", { // Lưu ý: URL này phải khớp với cấu hình trong Program.cs
        withCredentials: true
    })
    .build();

const chatWindow = document.getElementById("chatWindow");
const input = document.getElementById("messageInput");
const sendBtn = document.getElementById("sendBtn");
const loadingSpinner = document.getElementById("loadingHistory");

// ============= 1. KHỞI TẠO (LOAD HISTORY & CONNECT) ===============
document.addEventListener("DOMContentLoaded", function () {
    // Gọi API lấy lịch sử ngay khi load trang
    loadChatHistory();

    // Kết nối SignalR
    connection.start().then(() => {
        console.log("Connected to Hub!");

        // Join Room theo ID khách hàng
        connection.invoke("JoinRoom", parseInt(customerId))
            .then(() => console.log("Joined room Customer-" + customerId))
            .catch(err => console.error(err));

    }).catch(err => console.error(err));
});

// ============= 2. HÀM LẤY LỊCH SỬ TỪ API ===============
function loadChatHistory() {
    fetch('/Chat/GetHistory') // Gọi Action GetHistory trong Controller
        .then(response => {
            if (!response.ok) throw new Error("Lỗi tải lịch sử");
            return response.json();
        })
        .then(data => {
            // Ẩn loading
            if (loadingSpinner) loadingSpinner.style.display = 'none';

            // Render từng tin nhắn
            data.forEach(msg => {
                appendMessage(msg);
            });
        })
        .catch(error => {
            console.error('Error loading history:', error);
            if (loadingSpinner) loadingSpinner.innerText = "Không thể tải lịch sử chat.";
        });
}

// ============= 3. NHẬN TIN NHẮN REALTIME ===============
connection.on("ReceiveMessage", (msg) => {
    appendMessage(msg);
});

// ============= 4. HÀM RENDER TIN NHẮN (Dùng chung) ===============
function appendMessage(msg) {
    const div = document.createElement("div");

    // Chuẩn hóa dữ liệu (xử lý trường hợp Server trả về viết hoa/thường)
    const content = msg.content || msg.Content;
    const sentAt = msg.sentAt || msg.SentAt;
    const isMe = msg.isFromCustomer || msg.IsFromCustomer; // True: Khách (Tôi), False: Admin

    // Format thời gian
    const timeString = new Date(sentAt).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });

    if (isMe) {
        // === TIN NHẮN CỦA TÔI (BÊN PHẢI) ===
        div.innerHTML = `
            <div style="display: flex; justify-content: flex-end; margin: 8px 0;">
                <div style="background:#007bff; color:#fff; padding:8px 12px; border-radius:15px 15px 0 15px; max-width:75%; text-align:left; position: relative; word-wrap: break-word;">
                    <div>${content}</div>
                    <div style="font-size:10px; opacity:0.8; text-align:right; margin-top:4px;">${timeString}</div>
                </div>
            </div>
        `;
    } else {
        // === TIN NHẮN CỦA ADMIN (BÊN TRÁI) ===
        div.innerHTML = `
            <div style="display: flex; justify-content: flex-start; margin: 8px 0;">
                <div style="margin-right: 8px; display:flex; align-items:flex-end;">
                     <div style="width: 24px; height: 24px; background: #ccc; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-size: 10px; font-weight: bold;">AD</div>
                </div>
                <div style="background:#e4e6eb; color:#000; padding:8px 12px; border-radius:15px 15px 15px 0; max-width:75%; text-align:left; word-wrap: break-word;">
                    <div>${content}</div>
                    <div style="font-size:10px; opacity:0.6; margin-top:4px;">${timeString}</div>
                </div>
            </div>
        `;
    }

    chatWindow.appendChild(div);
    chatWindow.scrollTop = chatWindow.scrollHeight;
}

// ============= 5. GỬI TIN NHẮN ===============
function sendMessage() {
    let content = input.value.trim();
    if (!content) return;

    // Gửi qua SignalR
    connection.invoke("SendMessage", parseInt(customerId), content)
        .catch(err => console.error(err));

    input.value = "";
    input.focus();
}

// Sự kiện click nút Gửi
sendBtn.onclick = sendMessage;

// Sự kiện nhấn Enter
input.onkeypress = e => {
    if (e.key === "Enter") sendMessage();
};