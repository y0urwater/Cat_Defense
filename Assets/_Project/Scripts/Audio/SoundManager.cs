using System.Collections.Generic;
using UnityEngine;

public enum SfxType
{
    BossWarning,
    StageClear,
    StageFail
}

[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [System.Serializable]
    public struct SfxEntry
    {
        public SfxType type;
        public AudioClip clip;
        [Range(0f, 1f)] public float volumeScale;
    }

    [Header("BGM")]
    [SerializeField] private AudioClip backgroundMusic;
    [Range(0f, 1f)][SerializeField] private float bgmVolume = 0.5f;

    [Header("SFX")]
    [SerializeField] private List<SfxEntry> sfxEntries = new List<SfxEntry>();
    [Range(0f, 1f)][SerializeField] private float sfxVolume = 1.0f;

    private AudioSource _bgmSource;
    private AudioSource _sfxSource;
    private Dictionary<SfxType, SfxEntry> _sfxMap;
    private bool _hasStarted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        _bgmSource = GetComponent<AudioSource>();
        if (_bgmSource == null)
            _bgmSource = gameObject.AddComponent<AudioSource>();

        _bgmSource.playOnAwake = false;
        _bgmSource.loop = true;
        _bgmSource.volume = bgmVolume;
        _bgmSource.clip = backgroundMusic;
        if (_bgmSource.isPlaying)
            _bgmSource.Stop();

        _sfxSource = gameObject.AddComponent<AudioSource>();
        _sfxSource.playOnAwake = false;
        _sfxSource.loop = false;
        _sfxSource.volume = sfxVolume;

        _sfxMap = new Dictionary<SfxType, SfxEntry>();
        foreach (var entry in sfxEntries)
        {
            if (entry.clip != null && !_sfxMap.ContainsKey(entry.type))
            {
                _sfxMap.Add(entry.type, entry);
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void PlayBackgroundMusic()
    {
        if (_hasStarted || _bgmSource == null || backgroundMusic == null)
            return;

        _hasStarted = true;
        _bgmSource.clip = backgroundMusic;
        _bgmSource.loop = true;
        _bgmSource.Play();
    }

    public void PlaySfx(SfxType type)
    {
        if (_sfxSource == null || _sfxMap == null)
            return;

        if (_sfxMap.TryGetValue(type, out var entry) && entry.clip != null)
        {
            float scale = entry.volumeScale > 0f ? entry.volumeScale : 1f;
            _sfxSource.PlayOneShot(entry.clip, scale);
        }
    }

    public void PlaySfx(AudioClip clip, float volumeScale = 1f)
    {
        if (_sfxSource == null || clip == null)
            return;

        _sfxSource.PlayOneShot(clip, volumeScale);
    }
}