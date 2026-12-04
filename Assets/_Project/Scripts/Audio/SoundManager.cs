using UnityEngine;

 
 
 
[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour
{
     
    public static SoundManager Instance { get; private set; }

    [SerializeField] private AudioClip backgroundMusic;

    private AudioSource _source;
    private bool _hasStarted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        _source = GetComponent<AudioSource>();
        if (_source == null)
            _source = gameObject.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.loop = true;
        _source.clip = backgroundMusic;
        if (_source.isPlaying)
            _source.Stop();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

     
    public void PlayBackgroundMusic()
    {
        if (_hasStarted || _source == null || backgroundMusic == null)
            return;

        _hasStarted = true;
        _source.clip = backgroundMusic;
        _source.loop = true;
        _source.Play();
    }
}
