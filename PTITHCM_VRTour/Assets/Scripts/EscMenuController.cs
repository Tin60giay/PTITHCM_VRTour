using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System;
using System.Collections; // Bắt buộc phải có để hệ thống hiểu luồng IEnumerator (Coroutine)

public class EscMenuController : MonoBehaviour
{
    [Header("--- CẤU HÌNH CÁC PANEL ANH EM ---")]
    [Tooltip("Kéo chính cái Object EscMenu_Canvas ngoài Hierarchy vào đây")]
    [SerializeField] private GameObject mainEscCanvasObject;

    [Tooltip("Kéo Object SubPanel_HuongDan vào đây")]
    [SerializeField] private GameObject panelHuongDan;

    [Tooltip("Kéo Object SubPanel_ThanhTuu vào đây")]
    [SerializeField] private GameObject panelThanhTuu;


    [Header("--- CẤU HÌNH CÁC NÚT BẤM (BUTTONS) ---")]
    [SerializeField] private Button btnTiepTuc;
    [SerializeField] private Button btnHuongDan;
    [SerializeField] private Button btnThanhTuu;
    [SerializeField] private Button btnDangXuat;

    private bool isMenuOpen = false;

    private void Start()
    {
        // 1. Đảm bảo lúc mới vào game, toàn bộ Menu phải được ẩn sạch sẽ
        if (mainEscCanvasObject != null) mainEscCanvasObject.SetActive(false);
        if (panelHuongDan != null) panelHuongDan.SetActive(false);
        if (panelThanhTuu != null) panelThanhTuu.SetActive(false);

        // 2. Lắng nghe sự kiện Click chuột từ người dùng
        if (btnTiepTuc != null) btnTiepTuc.onClick.AddListener(DongMenuEsc);
        if (btnHuongDan != null) btnHuongDan.onClick.AddListener(XuLyBatTatPanelHuongDan);
        if (btnThanhTuu != null) btnThanhTuu.onClick.AddListener(XuLyBatTatPanelThanhTuu);
        if (btnDangXuat != null) btnDangXuat.onClick.AddListener(XuLyDangXuatVaThoat);
    }

    private void Update()
    {
        // Sử dụng hệ thống Input System đời mới để bắt phím chữ 'M' mở menu mượt mà, tránh lỗi 999+
        if (UnityEngine.InputSystem.Keyboard.current != null && 
            UnityEngine.InputSystem.Keyboard.current.mKey.wasPressedThisFrame)
        {
            if (isMenuOpen)
            {
                DongMenuEsc();
            }
            else
            {
                MoMenuEsc();
            }
        }
    }

    // --- CÁC HÀM XỬ LÝ ĐIỀU PHỐI LOGIC ---

    public void MoMenuEsc()
    {
        isMenuOpen = true;
        mainEscCanvasObject.SetActive(true);
        
        Time.timeScale = 0f; // 🛑 ĐÓNG BĂNG GAME: Tạm dừng toàn bộ chuyển động trong trường (NPC đứng im)
        
        Cursor.lockState = CursorLockMode.None; // Hiện chuột tự do để bấm nút tương tác
        Cursor.visible = true;
    }

    public void DongMenuEsc()
    {
        isMenuOpen = false;
        mainEscCanvasObject.SetActive(false);
        
        Time.timeScale = 1f; //CHẠY TIẾP: Trả lại thời gian thực cho game hoạt động bình thường
        
        if (panelHuongDan != null) panelHuongDan.SetActive(false);
        if (panelThanhTuu != null) panelThanhTuu.SetActive(false);
    }

    private void XuLyBatTatPanelHuongDan()
    {
        if (panelThanhTuu != null) panelThanhTuu.SetActive(false);
        if (panelHuongDan != null)
        {
            panelHuongDan.SetActive(!panelHuongDan.activeSelf);
        }
    }

    private void XuLyBatTatPanelThanhTuu()
    {
        if (panelHuongDan != null) panelHuongDan.SetActive(false);
        if (panelThanhTuu != null)
        {
            panelThanhTuu.SetActive(!panelThanhTuu.activeSelf);
        }
    }

    private void XuLyDangXuatVaThoat()
    {
        Debug.Log("<color=red>[ESC SYSTEM]</color> Người chơi chủ động bấm Đăng xuất.");

        // 1. Rã băng thời gian ngay lập tức để luồng mạng kết nối HTTP hoạt động bình thường
        Time.timeScale = 1f; 

        // 2. Nếu đang có phiên đăng nhập hợp lệ, tiến hành bắn API báo Logout lên NodeJS trước
        if (SessionManager.Instance != null && !string.IsNullOrEmpty(SessionManager.Instance.CurrentLoginId))
        {
            string urlLogout = "http://localhost:3000/api/auth/logout";
            string leftTimeIso = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            string jsonPayload = "{\"loginId\":\"" + SessionManager.Instance.CurrentLoginId + "\",\"sessionLeftTime\":\"" + leftTimeIso + "\"}";

            // Gọi tiến trình chạy ngầm qua Coroutine thực hiện bắn gói tin
            StartCoroutine(GuiAPILogoutChuDong(urlLogout, jsonPayload));
        }
        else
        {
            // Nếu không có session cũ (lỗi hệ thống), văng thẳng về màn hình Login luôn
            SceneManager.LoadScene(0);
        }
    }

    // 🔥 THÀNH PHẦN BỔ SUNG: Định nghĩa chi tiết tiến trình Coroutine gửi API Logout chạy ngầm
    private IEnumerator GuiAPILogoutChuDong(string url, string json)
    {
        using (UnityEngine.Networking.UnityWebRequest request = new UnityEngine.Networking.UnityWebRequest(url, "PUT"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            // Nhường luồng treo máy chờ Server xử lý cập nhật cơ sở dữ liệu SQL Server xong
            yield return request.SendWebRequest();

            if (request.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[ESC ERROR] Không thể cập nhật mốc thời gian Left_Time: {request.error}");
            }
            else
            {
                Debug.Log("<color=green>[ESC SUCCESS]</color> Đã cập nhật Session_Left_Time lên SQL Server thành công.");
            }
        }

        // 3. SAU KHI GỬI MẠNG THÀNH CÔNG: Mới tiến hành xóa RAM biến tĩnh và xóa Registry máy tính
        if (SessionManager.Instance != null)
        {
            SessionManager.Instance.ClearSession();
        }

        // 4. Cuối cùng thực hiện đổi cảnh đưa người chơi quay về màn hình đăng nhập bình thường
        SceneManager.LoadScene(0);
    }
}