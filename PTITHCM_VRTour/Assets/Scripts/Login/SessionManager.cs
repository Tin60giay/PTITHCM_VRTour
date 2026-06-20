using UnityEngine;
using UnityEngine.Networking; // Bắt buộc phải có để gọi UnityWebRequest
using System;

public class SessionManager : MonoBehaviour
{
    // Tạo Singleton để bất kỳ lúc nào cần kiểm tra "Sinh viên đã login chưa?" 
    public static SessionManager Instance { get; private set; }

    public string CurrentUserId { get; private set; }
    public string CurrentUsername { get; private set; }
    public string CurrentLoginId { get; private set; }
    
    // Thuộc tính kiểm tra trạng thái: Nếu có UserId tức là đã đăng nhập thành công
    public bool IsLoggedIn => !string.IsNullOrEmpty(CurrentUserId);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject); // Giữ file này xuyên suốt toàn bộ trò chơi
    }

    public void ClearSession()
    {
        // 1. Xóa sạch dữ liệu trên RAM để các script khác không đọc nhầm
        CurrentUserId = null;
        CurrentUsername = null;
        CurrentLoginId = null;

        // 2. Xóa sạch dữ liệu lưu ở Registry máy tính
        PlayerPrefs.DeleteKey("VR_UserId");
        PlayerPrefs.DeleteKey("VR_Username");
        PlayerPrefs.DeleteKey("VR_LoginId");
        
        Debug.Log("<color=white>[Session]</color> Đã giải phóng hoàn toàn bộ nhớ RAM và Registry của phiên đăng nhập cũ.");
    }

    // Hàm dùng để lưu trữ thông tin tài khoản khi kết nối API báo thành công
    public void SaveSession(string userId, string username, string loginId)
    {
        CurrentUserId = userId;
        CurrentUsername = username;
        CurrentLoginId = loginId;

        // Lưu trực tiếp xuống Registry máy tính để lưu trạng thái offline
        PlayerPrefs.SetString("VR_UserId", userId);
        PlayerPrefs.SetString("VR_Username", username);
        PlayerPrefs.SetString("VR_LoginId", loginId);
        
        Debug.Log($"<color=yellow>[Session] Đã ghi nhớ trạng thái đăng nhập của: {username}</color>");
    }

    // Sự kiện tự động kích hoạt khi đóng ứng dụng/ngắt Play game
    private void OnApplicationQuit()
    {
        // Kiểm tra xem người chơi đã đăng nhập và có Session hợp lệ chưa
        if (!string.IsNullOrEmpty(CurrentLoginId))
        {
            string urlAnBang = "http://localhost:3000/api/auth/logout"; 

            // Lấy mốc thời gian rời đi định dạng ISO giống SQL Server
            string leftTimeIso = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            
            string jsonPayload = "{\"loginId\":\"" + CurrentLoginId + "\",\"sessionLeftTime\":\"" + leftTimeIso + "\"}";

            using (UnityWebRequest request = new UnityWebRequest(urlAnBang, "PUT"))
            {
                byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");

                // Ép gửi ngay lập tức và đứng đợi kết quả (Bypass luồng Coroutine)
                request.SendWebRequest();

                // Tạo một vòng lặp siêu ngắn để ép Unity giữ ứng dụng sống thêm vài mili giây cho đến khi gửi xong mạng
                while (!request.isDone) { } 

                Debug.Log("<color=red>[SESSION]</color> Ứng dụng đang đóng! Đã gửi lệnh cập nhật Session_Left_Time thành công.");
            }
        }
    }
}