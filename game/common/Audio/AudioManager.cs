using Godot;

namespace GameTemplate.Common;

/// <summary>
/// 音频管理：Bgm 淡入淡出 / Sfx 单次播放 / 预加载 / 音量持久化（audio_settings 存档）。
/// 音乐音效开关静音由订阅 GameSettings.Changed 实现；实例随游戏会话退出（GameScope.Track）。
/// </summary>
public sealed partial class AudioManager : Node
{
    public static AudioManager? Instance { get; private set; }

    public const string AudioSettingsKey = "audio_settings";
    public const int DefaultFadeMs = 400;

    private AudioStreamPlayer _bgm = null!;
    private AudioStreamPlayer _sfx = null!;
    private string? _currentBgmPath;
    private Tween? _bgmTween;
    private double _bgmVolume = 1.0;
    private double _sfxVolume = 1.0;
    private bool _settingsSubscribed;

    public static AudioManager Ensure(Node parent)
    {
        if (Instance != null && GodotObject.IsInstanceValid(Instance))
        {
            return Instance;
        }
        var manager = new AudioManager { Name = "AudioManager" };
        parent.AddChild(manager);
        Instance = manager;
        GameScope.Track(manager);
        return manager;
    }

    public override void _Ready()
    {
        // 走独立总线（default_bus_layout.tres：Master/Bgm/Sfx），便于后续按总线做混音/设置
        _bgm = new AudioStreamPlayer { Name = "Bgm", Bus = "Bgm" };
        _sfx = new AudioStreamPlayer { Name = "Sfx", Bus = "Sfx" };
        AddChild(_bgm);
        AddChild(_sfx);
        LoadVolumes();
        if (!_settingsSubscribed)
        {
            GameSettings.Changed += OnSettingsChanged;
            _settingsSubscribed = true;
        }
    }

    // ---- 音量（浮点 0..1，走 SaveSystem 持久化） ----

    public double BgmVolume => _bgmVolume;
    public double SfxVolume => _sfxVolume;

    public void SetVolumes(double bgm, double sfx)
    {
        _bgmVolume = Math.Clamp(bgm, 0, 1);
        _sfxVolume = Math.Clamp(sfx, 0, 1);
        ApplyVolumes();
        SaveVolumes();
    }

    /// <summary>实际生效的 BGM 音量：叠加总开关静音。</summary>
    public double EffectiveBgmVolume => GameSettings.Music ? _bgmVolume : 0;

    private void ApplyVolumes()
    {
        _bgm.VolumeDb = Mathf.LinearToDb((float)EffectiveBgmVolume);
        _sfx.VolumeDb = Mathf.LinearToDb((float)(GameSettings.Sfx ? _sfxVolume : 0));
    }

    private void LoadVolumes()
    {
        var data = SaveSystem.Load<AudioSettingsData>(AudioSettingsKey);
        if (data != null)
        {
            _bgmVolume = Math.Clamp(data.BgmVolume, 0, 1);
            _sfxVolume = Math.Clamp(data.SfxVolume, 0, 1);
        }
        ApplyVolumes();
    }

    private void SaveVolumes()
    {
        SaveSystem.Save(AudioSettingsKey, new AudioSettingsData { BgmVolume = _bgmVolume, SfxVolume = _sfxVolume });
    }

    public sealed class AudioSettingsData
    {
        [System.Text.Json.Serialization.JsonPropertyName("bgm_volume")]
        public double BgmVolume { get; set; } = 1.0;

        [System.Text.Json.Serialization.JsonPropertyName("sfx_volume")]
        public double SfxVolume { get; set; } = 1.0;
    }

    // ---- BGM ----

    public void PlayBgm(string resPath, float fadeSeconds = 0.5f)
    {
        var stream = ResourceLoader.Load<AudioStream>(resPath);
        if (stream == null)
        {
            GD.PushWarning($"[AudioManager] bgm not found: {resPath}");
            return;
        }
        _currentBgmPath = resPath;
        KillBgmTween();
        _bgm.Stream = stream;
        _bgm.VolumeDb = fadeSeconds > 0 ? -40f : Mathf.LinearToDb((float)EffectiveBgmVolume);
        _bgm.Play();
        if (fadeSeconds > 0)
        {
            _bgmTween = CreateTween();
            _bgmTween.TweenProperty(_bgm, "volume_db", Mathf.LinearToDb((float)EffectiveBgmVolume), fadeSeconds);
        }
    }

    public void StopBgm(float fadeSeconds = 0.5f, bool clearPath = true)
    {
        if (clearPath)
        {
            _currentBgmPath = null;
        }
        KillBgmTween();
        if (!_bgm.Playing)
        {
            return;
        }
        if (fadeSeconds <= 0)
        {
            _bgm.Stop();
            return;
        }
        var stopToken = _currentBgmPath;
        _bgmTween = CreateTween();
        _bgmTween.TweenProperty(_bgm, "volume_db", -40f, fadeSeconds);
        _bgmTween.TweenCallback(Callable.From(() =>
        {
            if (_currentBgmPath == null || (!GameSettings.Music && _currentBgmPath == stopToken))
            {
                _bgm.Stop();
            }
        }));
    }

    public void Preload(string resPath)
    {
        ResourceLoader.Load<AudioStream>(resPath);
    }

    // ---- SFX ----

    public void PlaySfx(string resPath)
    {
        if (!GameSettings.Sfx)
        {
            return;
        }
        var stream = ResourceLoader.Load<AudioStream>(resPath);
        if (stream == null)
        {
            GD.PushWarning($"[AudioManager] sfx not found: {resPath}");
            return;
        }
        _sfx.Stream = stream;
        _sfx.Play();
    }

    // ---- 内部 ----

    private void OnSettingsChanged(PlayerSettings.SettingsChanged e)
    {
        if (e.Field is nameof(PlayerSettings.Music) or null)
        {
            if (!GameSettings.Music)
            {
                StopBgm(0.2f, clearPath: false);
            }
            else if (_currentBgmPath != null)
            {
                PlayBgm(_currentBgmPath, 0.2f);
            }
        }
        ApplyVolumes();
    }

    private void KillBgmTween()
    {
        if (_bgmTween != null && _bgmTween.IsValid())
        {
            _bgmTween.Kill();
        }
        _bgmTween = null;
    }

    public override void _ExitTree()
    {
        if (_settingsSubscribed)
        {
            GameSettings.Changed -= OnSettingsChanged;
            _settingsSubscribed = false;
        }
        KillBgmTween();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public static void ResetForTests() => Instance = null;
}
