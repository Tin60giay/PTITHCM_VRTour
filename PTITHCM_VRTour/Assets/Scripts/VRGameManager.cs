using UnityEngine;

public class VRGameManager : MonoBehaviour
{
    // Khởi tạo thực thể duy nhất (Singleton Pattern)
    public static VRGameManager Instance { get; private set; }

    [Header("Dữ Liệu Phiên Đăng Nhập")]
    public string CurrentLoginId = ""; // lưu loginId lấy từ DB
    public string CurrentUserId = "";
    public string CurrentUsername = "";

    private void Awake()
    {
        // Đảm bảo chỉ có duy nhất 1 GameManager tồn tại và không bị xóa khi đổi Scene
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}