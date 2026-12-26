using Unity.Cinemachine;
using UnityEngine;

public class MenuFlow : MonoBehaviour
{
    [SerializeField]public GameObject menu;
    [SerializeField]public GameObject canvasSelect;
    [SerializeField]public CinemachineCamera menuCam;
    [SerializeField]public PlayerMovement chroma, mono;
    [SerializeField]public PlayersLeash leash;
    [SerializeField]public Transform chromaStop, monoStop, cameraStop;
    [SerializeField]public float cameraSpeed = 5f;
    [SerializeField]public CharacterSelect select;
    [SerializeField]public Transform chromaStart, monoCage;
    [SerializeField]public GameObject barrier;
    private bool entering;

    private bool playing;

    void Start()
    {
        leash.enabled = false;
        chroma.SetLocked(true);
        mono.SetLocked(true);
        menu.SetActive(true);
        canvasSelect.SetActive(false);
        select.enabled = false;
        barrier.SetActive(false);
    }

    public void Play()
    {
        menu.SetActive(false);
        Run(chroma);
        Run(mono);
        playing = true;
    }

    void Run(PlayerMovement player)
    {
        player.SetLocked(false);
        player.SetInputBlocked(true);
        player.autoMove = 1f;
    }

    void Update()
    {
        if (entering && chroma.transform.position.x >= chromaStart.position.x)
        {
            entering = false;
            chroma.autoMove = 0f;
            chroma.SetInputBlocked(false);
            barrier.SetActive(true);
        }

        if (!playing) return;

        if (chroma.transform.position.x >= chromaStop.position.x) chroma.autoMove = 0f;
        if (mono.transform.position.x >= monoStop.position.x) mono.autoMove = 0f;

        Vector3 target = cameraStop.position;
        target.z = menuCam.transform.position.z;
        menuCam.transform.position = Vector3.MoveTowards(menuCam.transform.position, target, cameraSpeed * Time.deltaTime);

        if (chroma.autoMove == 0f && mono.autoMove == 0f && menuCam.transform.position == target)
        {
            playing = false;
            canvasSelect.SetActive(true);
            select.enabled = true;
        }
    }

    public void StartGame()
    {
        canvasSelect.SetActive(false);

        mono.autoMove = 0f;
        mono.GetComponent<Rigidbody2D>().position = monoCage.position;
        mono.transform.position = monoCage.position;
        mono.SetLocked(true);
        mono.SetInputBlocked(false);

        menuCam.gameObject.SetActive(false);

        chroma.autoMove = 1f;
        entering = true;
    }

    public void Quit()
    {
        Application.Quit();
    }
}