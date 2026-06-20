using System.Collections;
using UnityEngine;

public class DebugLoginTest : MonoBehaviour
{
    private void Start()
    {
        // Vừa vào game, chờ 2 giây để hệ thống ổn định rồi bắt đầu kích hoạt test tự động
        StartCoroutine(RunAutoTest());
    }

    private IEnumerator RunAutoTest()
    {
        Debug.Log("<color=white>[Test] Khởi động luồng giả lập hệ thống...</color>");
        
        // 1. TỰ ĐỘNG TẠO TÀI KHOẢN NGẪU NHIÊN
        // Mật khẩu bắt buộc chuẩn quy định VR_QD_02: >= 8 ký tự, có 1 chữ Hoa, 1 ký tự đặc biệt
        string usernameAo = "sinhvien" + Random.Range(1000, 9999); 
        string passwordAo = "Ptit@2026";
        string nameAo = "Sinh Viên Thử Nghiệm PTIT";

        Debug.Log($"[Test] Đang bắn lệnh ĐĂNG KÝ tài khoản: {usernameAo} sang Server Node.js...");

        yield return StartCoroutine(DatabaseManager.Instance.Register(
            usernameAo, passwordAo, nameAo,
            onSuccess => {
                Debug.Log($"<color=green>[Test] ĐĂNG KÝ THÀNH CÔNG!</color> ID tài khoản tạo ra: {onSuccess.userId}");
            },
            onError => {
                Debug.LogError($"[Test] Lỗi Đăng ký: {onError}");
            }
        ));

        // Nghỉ 2 giây để trạm API xử lý nạp dữ liệu vào SQL Server xong xuôi
        yield return new WaitForSeconds(2f); 

        // 2. TỰ ĐỘNG BẮN LỆNH ĐĂNG NHẬP
        Debug.Log($"[Test] Đang bắn lệnh ĐĂNG NHẬP bằng tài khoản vừa tạo ({usernameAo})...");

        yield return StartCoroutine(DatabaseManager.Instance.Login(
            usernameAo, passwordAo,
            onSuccess => {
                Debug.Log($"<color=cyan>[Test] ĐĂNG NHẬP THÀNH CÔNG RỰC RỠ!</color> Hệ thống chào mừng: {onSuccess.username}");
                // Ép SessionManager lưu lại trạng thái làm việc
                SessionManager.Instance.SaveSession(onSuccess.userId, onSuccess.username, onSuccess.loginId);
            },
            onError => {
                Debug.LogError($"[Test] Lỗi Đăng nhập: {onError}");
            }
        ));
    }
}