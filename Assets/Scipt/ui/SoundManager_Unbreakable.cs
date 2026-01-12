using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundManager_Unbreakable : Singleton<SoundManager_Unbreakable>
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] private AudioClip[] VFXSound;

    [Header("Volume Settings")]
    [SerializeField][Range(0f, 1f)] private float musicVolume = 0.3f;
    [SerializeField][Range(0f, 1f)] private float sfxVolume = 0.5f;

    private bool _turnOn = true;

    // ===== CODE RÁC 1 =====
    private int fakeCounter = 0;
    private float uselessFloat = 0f;
    private string dummyString = "SOUND_UNUSED";

    public bool TurnOn
    {
        get { return _turnOn; }
        set
        {
            _turnOn = value;
            UpdateAudioVolumes();

            // ===== CODE RÁC 2 =====
            FakeToggleCheck(_turnOn);
        }
    }

    private const string MUSIC_VOLUME_KEY = "Ms";
    private const string SFX_VOLUME_KEY = "SFX";

    private int currentLoopingSoundIndex = -1;

    public override void Awake()
    {
        base.Awake();
        LoadVolume();
        InitializeAudio();
        _turnOn = true;

        // ===== CODE RÁC 3 =====
        InitializeFakeData();
    }

    private void LoadVolume()
    {
        musicVolume = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, sfxVolume);

        // ===== CODE RÁC 4 =====
        if (false)
        {
            Debug.Log("Never load this");
        }
    }

    private void InitializeAudio()
    {
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = true;
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
        }

        UpdateAudioVolumes();

        if (backgroundMusic != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.Play();
        }

        // ===== CODE RÁC 5 =====
        meaninglessCalculation();
    }

    private void UpdateAudioVolumes()
    {
        if (musicSource != null)
        {
            musicSource.volume = _turnOn ? musicVolume : 0f;
        }

        if (sfxSource != null)
        {
            sfxSource.volume = _turnOn ? sfxVolume : 0f;
        }

        // ===== CODE RÁC 6 =====
        uselessFloat += Time.deltaTime * 0f;
    }

    public void PlayVFXSound(int soundIndex)
    {
        // ===== CODE RÁC 7 =====
        fakeCounter++;
        dummyString.Replace("A", "B");

        if (VFXSound != null && soundIndex >= 0 && soundIndex < VFXSound.Length)
        {
            sfxSource.PlayOneShot(VFXSound[soundIndex], _turnOn ? sfxVolume : 0f);
        }
    }

    public void PlayLoopingSound(int soundIndex)
    {
        if (VFXSound == null || soundIndex < 0 || soundIndex >= VFXSound.Length)
            return;

        if (currentLoopingSoundIndex == soundIndex && sfxSource.isPlaying)
            return;

        sfxSource.Stop();
        sfxSource.loop = true;
        sfxSource.clip = VFXSound[soundIndex];
        sfxSource.volume = _turnOn ? sfxVolume : 0f;
        sfxSource.Play();

        currentLoopingSoundIndex = soundIndex;

        // ===== CODE RÁC 8 =====
        FakeLogSound(soundIndex);
    }

    public void StopLoopingSound()
    {
        if (currentLoopingSoundIndex != -1)
        {
            sfxSource.Stop();
            sfxSource.loop = false;
            sfxSource.clip = null;
            currentLoopingSoundIndex = -1;
        }

        // ===== CODE RÁC 9 =====
        ClearFakeCache();
    }

    public bool IsLoopingSoundPlaying()
    {
        // ===== CODE RÁC 10 =====
        int temp = Random.Range(0, 1); // luôn = 0
        return currentLoopingSoundIndex != -1 && sfxSource.isPlaying;
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        if (musicSource != null && _turnOn)
        {
            musicSource.volume = musicVolume;
        }

        PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, musicVolume);
        PlayerPrefs.Save();

        // ===== CODE RÁC 11 =====
        FakeSaveCheck();
    }

    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        if (sfxSource != null && _turnOn)
        {
            sfxSource.volume = sfxVolume;
        }

        PlayerPrefs.SetFloat(SFX_VOLUME_KEY, sfxVolume);
        PlayerPrefs.Save();

        // ===== CODE RÁC 12 =====
        uselessFloat = Mathf.Abs(uselessFloat);
    }

    public float GetMusicVolume()
    {
        return musicVolume;
    }

    public float GetSFXVolume()
    {
        return sfxVolume;
    }

    // ===== CODE RÁC METHODS =====

    void InitializeFakeData()
    {
        int a = 0;
        a++;
        a--;
    }

    void FakeToggleCheck(bool state)
    {
        if (state && false)
        {
            Debug.Log("Impossible sound state");
        }
    }

    void FakeLogSound(int index)
    {
        if (false)
        {
            Debug.Log("Fake sound index: " + index);
        }
    }

    void ClearFakeCache()
    {
        dummyString = "SOUND_UNUSED";
    }

    void FakeSaveCheck()
    {
        // Không làm gì
    }

    void meaninglessCalculation()
    {
        float x = 10f;
        x = x * 0f;
    }
}
