using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class NPCRespawnLoop : MonoBehaviour
{
    private NavMeshAgent agent;
    private Animator anim;
    private AudioSource loaBuocChan;


    [Header("Tọa Độ Hệ Thống")]
    public Transform diemXuatPhat;   
    public Transform diemDichDen;    
    
    [Header("Cài Đặt Thời Gian")]
    public float thoiGianHoiSinh = 2f; 

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        loaBuocChan = GetComponent<AudioSource>();

        KhoiDongVongLapNPC();
    }

    void Update()
    {
        if (agent == null || diemDichDen == null) return;

        // Ép xoay mặt theo hướng di chuyển
        if (agent.enabled && !agent.isStopped && agent.velocity.sqrMagnitude > 0.1f)
        {
            transform.rotation = Quaternion.LookRotation(agent.velocity.normalized);
            if (loaBuocChan != null && !loaBuocChan.isPlaying)
            {
                loaBuocChan.Play();
            }
        }
        else
        {
            if (loaBuocChan != null && loaBuocChan.isPlaying)
            {
                loaBuocChan.Stop();
            }
        }



        // Kiểm tra chạy sát đích
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            StartCoroutine(ChuoiKichHoatHoiSinh());
        }
    }

    void KhoiDongVongLapNPC()
    {
        if (diemXuatPhat == null || diemDichDen == null) return;

        transform.position = diemXuatPhat.position;
        
        if (agent != null)
        {
            agent.enabled = true;
            agent.Warp(diemXuatPhat.position); 
            agent.isStopped = false;
            agent.SetDestination(diemDichDen.position);
        }
        
        if (anim != null)
        {
            anim.Play("Run_Var1", 0, 0f);
        }
    }

    IEnumerator ChuoiKichHoatHoiSinh()
    {
        if (agent != null) agent.isStopped = true;
        if (loaBuocChan != null)
        {
            loaBuocChan.Stop();
        }
        transform.position = new Vector3(0, -100, 0); 
        yield return new WaitForSeconds(thoiGianHoiSinh);
        
        KhoiDongVongLapNPC();
    }
}