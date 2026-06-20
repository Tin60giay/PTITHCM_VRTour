using System;
using TMPro; // Đảm bảo giữ nguyên thư viện TextMesh Pro để không bị lỗi đỏ biến UI
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class LoginManager : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("--- PANEL MANAGEMENT ---")]
    [SerializeField] private GameObject loginPanel;    // Kéo LoginPanel vào đây
    [SerializeField] private GameObject registerPanel; // Kéo RegisterPanel vào đây

    [Header("--- LOGIN FIELDS ---")]
    [SerializeField] private TMP_InputField loginUsernameInput; 
    [SerializeField] private TMP_InputField loginPasswordInput; 
    [SerializeField] private Button loginButton;                

    [Header("--- REGISTER FIELDS ---")]
    [SerializeField] private TMP_InputField regUsernameInput;
    [SerializeField] private TMP_InputField regPasswordInput;
    [SerializeField] private TMP_InputField regNameInput;
    [SerializeField] private Button registerSubmitButton; // Nút Tạo tài khoản
    [SerializeField] private Button backToLoginButton;    // Nút Quay lại đăng nhập

    [Header("--- COMMON UI ---")]
    [SerializeField] private TextMeshProUGUI errorText;         
    [SerializeField] private Image buttonBgImage; // Hình nền của nút Login để làm hiệu ứng Hover

    private Color colorBinhThuong = new Color32(0, 68, 170, 255); 
    private Color colorNeonHover  = new Color32(0, 240, 255, 255); 

    private void Awake()
    {
        // 🔍 Quét và gom toàn bộ các Object EventSystem đang tồn tại ngoài Hierarchy khi Scene Login vừa load xong
        UnityEngine.EventSystems.EventSystem[] danhSachEventSystems = FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None);

        // 🛑 ĐÃ SỬA CHUẨN C#:.length viết thường đổi thành .Length viết hoa để dứt điểm lỗi biên dịch
        if (danhSachEventSystems != null && danhSachEventSystems.Length > 1)
        {
            Debug.LogWarning("<color=orange>[UI CLEANER]</color> Phát hiện xung đột EventSystem xuyên Scene! Tiến hành dọn dẹp...");

            for (int i = 0; i < danhSachEventSystems.Length; i++)
            {
                // Giữ lại đúng con EventSystem gốc thuộc về LoginScene hiện tại dựa vào tên Cảnh
                if (danhSachEventSystems[i].gameObject.scene.name == gameObject.scene.name)
                {
                    // Kích hoạt lại để đảm bảo nó phản hồi chuột tốt
                    danhSachEventSystems[i].gameObject.SetActive(true); 
                }
                else
                {
                    // 🎯 TIÊU DIỆT: Xóa sổ ngay lập tức con EventSystem từ Map VR mang sang phá đám
                    Destroy(danhSachEventSystems[i].gameObject);
                }
            }
        }
    }

    private void Start()
    {


        // Gán sự kiện cho các nút bấm Đăng Nhập
        if (loginButton != null) loginButton.onClick.AddListener(OnLoginButtonClicked);
        
        // Gán sự kiện chuyển đổi qua lại giữa 2 Panel
        if (backToLoginButton != null) backToLoginButton.onClick.AddListener(() => SwitchPanel(true));
        
        // Gán sự kiện xử lý Đăng Ký
        if (registerSubmitButton != null) registerSubmitButton.onClick.AddListener(OnRegisterSubmitButtonClicked);

        // Mặc định ban đầu ẩn chữ báo lỗi và ẩn panel đăng ký
        if (errorText != null) errorText.gameObject.SetActive(false);
        SwitchPanel(true);

        if (buttonBgImage != null) buttonBgImage.color = colorBinhThuong;
    }

    // Hàm chuyển đổi ẩn hiện Panel Đăng nhập / Đăng ký
    private void SwitchPanel(bool showLogin)
    {
        if (loginPanel != null) loginPanel.SetActive(showLogin);
        if (registerPanel != null) registerPanel.SetActive(!showLogin);
        if (errorText != null) errorText.gameObject.SetActive(false);
    }

    // Hàm gọi chuyển đổi từ giao diện Login sang giao diện Đăng ký
    public void GoToRegisterPanel()
    {
        SwitchPanel(false);
    }

    // --- XỬ LÝ ĐĂNG NHẬP ---
    private void OnLoginButtonClicked()
    {
        string username = loginUsernameInput.text.Trim();
        string password = loginPasswordInput.text;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password)) {
            ShowError("Vui lòng nhập đầy đủ tài khoản và mật khẩu!", Color.red);
            return;
        }

        ShowError("Đang kết nối hệ thống...", Color.cyan);

        StartCoroutine(DatabaseManager.Instance.Login(username, password,
            onSuccess => {
                Debug.Log($"[UI] Đăng nhập thành công: {onSuccess.username}");
                SessionManager.Instance.SaveSession(onSuccess.userId, onSuccess.username, onSuccess.loginId);
                SceneManager.LoadScene(1); // Vào thẳng map VR
            },
            onError => { ShowError(onError, Color.red); }
        ));
    }

    // --- XỬ LÝ ĐĂNG KÝ (TỰ ĐỘNG BẮN VÀO DATABASE QUA NODE.JS) ---
    private void OnRegisterSubmitButtonClicked()
    {
        string username = regUsernameInput.text.Trim();
        string password = regPasswordInput.text;
        string fullName = regNameInput.text.Trim();

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(fullName)) {
            ShowError("Vui lòng điền đầy đủ tất cả các ô trống!", Color.red);
            return;
        }

        ShowError("Đang tiến hành đăng ký tài khoản...", Color.cyan);

        // Gọi hàm Register của DatabaseManager gửi dữ liệu sang /api/auth/register của Node.js
        StartCoroutine(DatabaseManager.Instance.Register(username, password, fullName,
            onSuccess => {
                ShowError($"Đăng ký thành công tài khoản {username}! Quay lại đăng nhập thôi.", Color.green);
                // Sau 2 giây tự động chuyển về màn hình đăng nhập để người dùng gõ test
                Invoke("AutoReturnToLogin", 2.0f);
            },
            onError => {
                ShowError(onError, Color.red); // Hiện lỗi từ Node.js quật về nếu mật khẩu yếu hoặc trùng tên
            }
        ));
    }

    private void AutoReturnToLogin()
    {
        SwitchPanel(true);
        loginUsernameInput.text = regUsernameInput.text; // Tự điền luôn tài khoản vừa tạo sang ô đăng nhập
        loginPasswordInput.text = "";
    }

    private void ShowError(string message, Color textColor)
    {
        if (errorText != null) {
            errorText.text = message;
            errorText.color = textColor;
            errorText.gameObject.SetActive(true);
        }
    }

    // --- HOVER EFFECT ---
    public void OnPointerEnter(PointerEventData eventData) {
        if (loginButton != null && (eventData.pointerCurrentRaycast.gameObject == loginButton.gameObject || eventData.pointerCurrentRaycast.gameObject.transform.IsChildOf(loginButton.transform))) {
            if (buttonBgImage != null) buttonBgImage.color = colorNeonHover;
            loginButton.transform.localScale = new Vector3(1.05f, 1.05f, 1.05f);
        }
    }

    public void OnPointerExit(PointerEventData eventData) {
        if (buttonBgImage != null) buttonBgImage.color = colorBinhThuong;
        if (loginButton != null) loginButton.transform.localScale = Vector3.one;
    }
}