using UnityEngine;
using UnityEngine.Networking;
using TMPro; // Bắt buộc phải có để điều khiển TextMeshPro
using System;
using System.Collections;

public class ZoneTriggerLog : MonoBehaviour
{
    [Header("Cấu Hình Kết Nối API")]
    [SerializeField] private string urlApiBase = "http://localhost:3000/api/activitylog"; 

    [Header("Cấu Hình Địa Điểm SQL")]
    [SerializeField] private string location_Id; 
    [Tooltip("Nhập tên hiển thị tiếng Việt, ví dụ: Phòng Hội Trường")]
    [SerializeField] private string location_Name; 

    [Header("Cấu Hình Giao Diện UI")]
    [Tooltip("Kéo Object TextMeshPro trên màn hình camera vào đây")]
    [SerializeField] private TextMeshProUGUI khuVucTextHienThi;
    [SerializeField] private float thoiGianHienChu = 3.0f; // Chữ hiện lên 3 giây rồi biến mất

    // Các biến trạng thái nội bộ
    private string currentLog_Id = ""; 
    private string currentLogin_Id = ""; // Tạm thời lấy mã phiên đăng nhập hiện tại
    private bool isProcessingAPI = false;
    private bool daKhamPhaLanNaoChua = false; // Chốt chặn kiểm tra "Lần đầu tiên vào"


    private void Start()
        {
            // 🔥 ĐẤU NỐI ĐỘNG: Tự động rút mã phiên đăng nhập thực tế từ SessionManager 
            if (SessionManager.Instance != null && !string.IsNullOrEmpty(SessionManager.Instance.CurrentLoginId))
            {
                currentLogin_Id = SessionManager.Instance.CurrentLoginId;
                Debug.Log($"<color=cyan>[TRIGGER SYNC]</color> {gameObject.name} đã đồng bộ thành công với Login_Id: {currentLogin_Id} từ SessionManager.");
            }
            else
            {
                // Phương án dự phòng giữ nguyên mã đăng nhập cứng nếu không tìm thấy SessionManager hoặc Login_Id
                currentLogin_Id = "LOG_1779809595628"; 
                Debug.LogWarning($"[TRIGGER WARNING] Không tìm thấy SessionManager! Sử dụng Login_Id dự phòng: {currentLogin_Id}");
            }
        }

    private void OnTriggerEnter(Collider other)
    {
        CharacterController coTheNguoiChoi = other.GetComponent<CharacterController>();

        if (coTheNguoiChoi != null && !isProcessingAPI && string.IsNullOrEmpty(currentLog_Id))
        {
            // 1. XỬ LÝ IN CHỮ LÊN MÀN HÌNH NẾU LÀ LẦN ĐẦU TIÊN ĐẶT CHÂN ĐẾN
            if (!daKhamPhaLanNaoChua)
            {
                daKhamPhaLanNaoChua = true; // Khóa lại, lần sau vào lại phòng này sẽ không hiện chữ nữa
                if (khuVucTextHienThi != null)
                {
                    StartCoroutine(HienThiTenKhuVucLenManHinh());
                }
            }

            // 2. XỬ LÝ BẮN API LƯU LOG XUỐNG SQL SERVER (GIỮ NGUYÊN)
            currentLog_Id = "LOG_ACT_" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string enterTimeIso = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            Debug.Log($"<color=green>[VR TRIGGER]</color> Thân nhân vật chạm vạch {location_Id}. Bắn POST...");
            StartCoroutine(GuiAPIPostVaoKhuVuc(currentLog_Id, currentLogin_Id, location_Id, enterTimeIso));
        }
    }

    private void OnTriggerExit(Collider other)
    {
        CharacterController coTheNguoiChoi = other.GetComponent<CharacterController>();

        if (coTheNguoiChoi != null && !string.IsNullOrEmpty(currentLog_Id) && !isProcessingAPI)
        {
            string leaveTimeIso = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            Debug.Log($"<color=orange>[VR TRIGGER]</color> Thân nhân vật rời vùng {location_Id}. Bắn PUT...");
            StartCoroutine(GuiAPIPutRaiKhuVuc(currentLog_Id, leaveTimeIso));
            currentLog_Id = "";
        }
    }

    // Tiến trình xử lý hiệu ứng bật chữ, chờ vài giây rồi tắt
    private IEnumerator HienThiTenKhuVucLenManHinh()
    {
        khuVucTextHienThi.text = "Chào mừng bạn đến với: " + location_Name;
        khuVucTextHienThi.gameObject.SetActive(true); // Bật chữ lên màn hình

        yield return new WaitForSeconds(thoiGianHienChu); // Chờ 3 giây

        khuVucTextHienThi.gameObject.SetActive(false); // Ẩn chữ đi
    }

    // --- CÁC TIẾN TRÌNH API GIỮ NGUYÊN KHỚP VỚI NODEJS ---
    private IEnumerator GuiAPIPostVaoKhuVuc(string logId, string loginId, string locId, string enterTime)
    {
        isProcessingAPI = true;
        DataGoiLogVao dataVao = new DataGoiLogVao() { Log_Id = logId, Login_Id = loginId, Location_Id = locId, Enter_Time = enterTime };
        string jsonPayload = JsonUtility.ToJson(dataVao);
        using (UnityWebRequest request = new UnityWebRequest(urlApiBase, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            yield return request.SendWebRequest();
        }
        isProcessingAPI = false;
    }

    private IEnumerator GuiAPIPutRaiKhuVuc(string logId, string leaveTime)
    {
        isProcessingAPI = true;
        DataGoiLogRa dataRa = new DataGoiLogRa() { Log_Id = logId, Leave_Time = leaveTime };
        string jsonPayload = JsonUtility.ToJson(dataRa);
        using (UnityWebRequest request = new UnityWebRequest($"{urlApiBase}/{logId}", "PUT"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            yield return request.SendWebRequest();
        }
        isProcessingAPI = false;
    }

    [Serializable] public class DataGoiLogVao { public string Log_Id; public string Login_Id; public string Location_Id; public string Enter_Time; }
    [Serializable] public class DataGoiLogRa { public string Log_Id; public string Leave_Time; }
}