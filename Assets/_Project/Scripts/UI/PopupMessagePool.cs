using UnityEngine;
using UnityEngine.Pool;

 
 
 
public class PopupMessagePool : MonoBehaviour
{
    public static PopupMessagePool Instance { get; private set; }

    [SerializeField] private Canvas popupCanvas;
    [SerializeField] private PopupMessage messagePrefab;
    [SerializeField] private int defaultCapacity = 30;

    private ObjectPool<PopupMessage> _pool;

    private Transform PopupParent => popupCanvas != null ? popupCanvas.transform : transform;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (popupCanvas == null)
            popupCanvas = GetComponent<Canvas>();

        if (messagePrefab == null)
            return;

        _pool = new ObjectPool<PopupMessage>(
            createFunc: () => Instantiate(messagePrefab, PopupParent),
            actionOnGet: message => message.gameObject.SetActive(true),
            actionOnRelease: message =>
            {
                message.Stop();
                message.transform.SetParent(PopupParent, false);
                message.gameObject.SetActive(false);
            },
            actionOnDestroy: message =>
            {
                if (message != null)
                    Destroy(message.gameObject);
            },
            defaultCapacity: Mathf.Max(1, defaultCapacity));

        Prewarm(defaultCapacity);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        _pool?.Dispose();
        _pool = null;
    }

     
    public void Show(string message, Color color, Vector3 position, bool isUpper = true, bool randomVertical = true)
    {
        Show(message, color, position, randomHorizontal: true, horizontalOffset: 0f, isUpper: isUpper, randomVertical: randomVertical);
    }

     
    public void Show(string message, Color color, Vector3 position, float horizontalOffset, bool isUpper = true, bool randomVertical = true)
    {
        Show(message, color, position, randomHorizontal: false, horizontalOffset: horizontalOffset, isUpper: isUpper, randomVertical: randomVertical);
    }

    private void Show(string message, Color color, Vector3 position, bool randomHorizontal, float horizontalOffset, bool isUpper = true, bool randomVertical = true)
    {
        if (_pool == null || string.IsNullOrEmpty(message))
            return;

        PopupMessage popup = _pool.Get();
        popup.OnFinished += HandleFinished;
        if (randomHorizontal)
            popup.Play(message, color, position, randomVertical: randomVertical, isUpper: isUpper);
        else
            popup.Play(message, color, position, horizontalOffset, randomVertical: randomVertical, isUpper: isUpper);
    }

    private void HandleFinished(PopupMessage popup)
    {
        popup.OnFinished -= HandleFinished;
        _pool.Release(popup);
    }

     
    private void Prewarm(int count)
    {
        PopupMessage[] created = new PopupMessage[count];
        for (int i = 0; i < created.Length; i++)
            created[i] = _pool.Get();

        for (int i = 0; i < created.Length; i++)
            _pool.Release(created[i]);
    }
}
