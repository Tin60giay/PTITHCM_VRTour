using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

// Khuôn mẫu để hứng các gói phản hồi từ server
[Serializable]
public class LoginResponse
{
    public string userId;
    public string username;
    public string loginId;
}

[Serializable]
public class RegisterResponse
{
    public string userId;
    public string username;
}

public class DatabaseManager : MonoBehaviour
{
    // Tạo Singleton để các script khác dễ dàng gọi tới
    public static DatabaseManager Instance { get; private set; }

    // Đường dẫn dẫn thẳng tới Server Node.js đang chạy ở cổng 3000 của bro
    private const string BASE_URL = "http://localhost:3000/api";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject); // Chuyển scene không bị mất file này
    }

    // Hàm xử lý logic Đăng Nhập chạy ngầm
    public IEnumerator Login(string username, string password, Action<LoginResponse> onSuccess, Action<string> onError)
    {
        // Tạo một cái form đóng gói tài khoản mật khẩu
        WWWForm form = new WWWForm();
        form.AddField("username", username);
        form.AddField("password", password);

        // Bắn dữ liệu dạng POST lên API login của Node.js
        using (UnityWebRequest request = UnityWebRequest.Post($"{BASE_URL}/auth/login", form))
        {
            request.timeout = 10; // Quá 10 giây không phản hồi thì hủy kết nối

            yield return request.SendWebRequest(); // Treo máy chờ server phản hồi

            if (request.result == UnityWebRequest.Result.Success)
            {
                string json = request.downloadHandler.text;
                // Ép chuỗi văn bản JSON nhận được từ Node.js chuyển thành Object C# để dùng
                LoginResponse response = JsonUtility.FromJson<LoginResponse>(json);

                if (response != null && !string.IsNullOrEmpty(response.userId))
                {
                    onSuccess?.Invoke(response); // Chạy lệnh khi thành công
                }
                else
                {
                    onError?.Invoke("Đăng nhập thất bại.");
                }
            }
            else
            {
                // Tự động phân tích các mã lỗi trả về từ máy chủ
                string errorMsg = request.responseCode switch
                {
                    401 => "Tên đăng nhập hoặc mật khẩu không đúng!",
                    0 => "Không thể kết nối server Backend. Bro đã chạy lệnh node server.js chưa?",
                    _ => $"Lỗi hệ thống ({request.responseCode}): {request.error}"
                };
                onError?.Invoke(errorMsg);
            }
        }
    }

    // Hàm xử lý logic Đăng Ký tài khoản mới
    public IEnumerator Register(string username, string password, string name, Action<RegisterResponse> onSuccess, Action<string> onError)
    {
        WWWForm form = new WWWForm();
        form.AddField("username", username);
        form.AddField("password", password);
        form.AddField("name", name);

        using (UnityWebRequest request = UnityWebRequest.Post($"{BASE_URL}/auth/register", form))
        {
            request.timeout = 10;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string json = request.downloadHandler.text;
                RegisterResponse response = JsonUtility.FromJson<RegisterResponse>(json);

                if (response != null && !string.IsNullOrEmpty(response.userId))
                {
                    onSuccess?.Invoke(response);
                }
                else
                {
                    onError?.Invoke("Đăng ký thất bại.");
                }
            }
            else
            {
                string errorMsg = request.responseCode switch
                {
                    409 => "Tên đăng nhập này đã tồn tại!",
                    400 => "Mật khẩu quá yếu! Theo quy định VR_QD_02 phải có 8 ký tự, 1 chữ Hoa, 1 ký tự đặc biệt.",
                    0 => "Không thể kết nối tới Server.",
                    _ => $"Lỗi hệ thống ({request.responseCode}): {request.error}"
                };
                onError?.Invoke(errorMsg);
            }
        }
    }
}
