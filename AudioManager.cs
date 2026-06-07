// Last Human — gestione audio (singleton)
// pool separati per sfx e zombie, così gli spari non sovrascrivono i groans
using Godot;
using System.Collections.Generic;

public partial class AudioManager : Node
{
    public static AudioManager Instance { get; private set; }

    private AudioStreamPlayer   _musicPlayer;

    // pool sfx armi/generali
    private const int           SfxPoolSize = 12;
    private AudioStreamPlayer[] _sfxPool;
    private int                 _sfxNext = 0;

    // pool audio zombie dedicato — gli spari non li sovrascrivono
    private const int           ZombiePoolSize = 6;
    private AudioStreamPlayer[] _zombiePool;
    private int                 _zombieNext = 0;

    // slot audio zombie con priorità distanza: max 3 groans contemporanei
    private const int   ZombieAudioMaxSlots    = 3;
    private const float ZombieAudioMinCooldown = 4f;
    private const float ZombieAudioMaxCooldown = 8f;
    private readonly (Vector2 pos, double freeAt)[] _zombieSlots =
        new (Vector2, double)[ZombieAudioMaxSlots];

    private readonly Dictionary<string, AudioStream> _cache = new();

    // ── Volume state (linear 0–1) ─────────────────────────────────────────────
    private float _musicVol  = 0.60f;
    private float _sfxVol    = 1.00f;

    public override void _Ready()
    {
        // mantieni la prima istanza tra i cambi scena
        if (Instance != null && IsInstanceValid(Instance)) { QueueFree(); return; }
        Instance = this;

        _musicPlayer = new AudioStreamPlayer { Bus = "Master", VolumeDb = -4f };
        AddChild(_musicPlayer);

        _sfxPool = new AudioStreamPlayer[SfxPoolSize];
        for (int i = 0; i < SfxPoolSize; i++)
        {
            _sfxPool[i] = new AudioStreamPlayer { Bus = "Master" };
            AddChild(_sfxPool[i]);
        }

        _zombiePool = new AudioStreamPlayer[ZombiePoolSize];
        for (int i = 0; i < ZombiePoolSize; i++)
        {
            _zombiePool[i] = new AudioStreamPlayer { Bus = "Master" };
            AddChild(_zombiePool[i]);
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationExitTree && Instance == this)
            Instance = null;
    }

    // volume

    public void SetMasterVolume(float v)
    {
        v = Mathf.Clamp(v, 0f, 1f);
        int bus = AudioServer.GetBusIndex("Master");
        AudioServer.SetBusVolumeDb(bus, v < 0.001f ? -80f : Mathf.LinearToDb(v));
    }

    public void SetMusicVolume(float v)
    {
        _musicVol = Mathf.Clamp(v, 0f, 1f);
        float db  = _musicVol < 0.001f ? -80f : Mathf.LinearToDb(_musicVol) - 4f;
        _musicPlayer.VolumeDb = db;
    }

    public void SetSfxVolume(float v) => _sfxVol = Mathf.Clamp(v, 0f, 1f);

    public void SetMuted(bool mute) =>
        AudioServer.SetBusMute(AudioServer.GetBusIndex("Master"), mute);

    // musica — evita di ripartire se è già la stessa traccia
    public void PlayMusic(string path, float volumeDb = -10f)
    {
        var stream = Load(path);
        if (stream == null) return;

        // evito di ripartire con la stessa traccia
        if (_musicPlayer.Stream == stream && _musicPlayer.Playing) return;

        SetLoop(stream, true);
        float musicOffset     = _musicVol < 0.001f ? -80f : Mathf.LinearToDb(_musicVol);
        _musicPlayer.Stream   = stream;
        _musicPlayer.VolumeDb = volumeDb + musicOffset;
        _musicPlayer.Play();
    }

    public void StopMusic() => _musicPlayer.Stop();

    public void FadeOutMusic(float duration = 1.2f)
    {
        if (!_musicPlayer.Playing) return;
        var t = _musicPlayer.CreateTween();
        t.TweenProperty(_musicPlayer, "volume_db", -80f, duration);
        t.TweenCallback(Callable.From(_musicPlayer.Stop));
    }

    // preload — carica tutto in cache così non lagga al primo sparo
    public void PreloadAll(string[] paths)
    {
        foreach (var p in paths) Load(p);
    }

    // sfx generale
    public void PlaySfx(string path, float volumeDb = 0f, float pitch = 1f)
    {
        var stream = Load(path);
        if (stream == null) return;

        float sfxOffset = _sfxVol < 0.001f ? -80f : Mathf.LinearToDb(_sfxVol);
        var p = _sfxPool[_sfxNext % SfxPoolSize];
        _sfxNext++;
        p.Stream     = stream;
        p.VolumeDb   = volumeDb + sfxOffset;
        p.PitchScale = pitch;
        p.Play();
    }

    // controlla se questo zombie può fare un groan (max 3 contemporanei, priorità distanza)
    public bool RegisterZombieAudio(Vector2 zombiePos)
    {
        double now  = Time.GetTicksMsec() / 1000.0;
        var    tree = Engine.GetMainLoop() as SceneTree;
        var    playerNode = tree?.GetFirstNodeInGroup("player") as Node2D;
        float  myDist = playerNode != null ? zombiePos.DistanceTo(playerNode.GlobalPosition) : float.MaxValue;

        // prima provo uno slot libero
        for (int i = 0; i < ZombieAudioMaxSlots; i++)
        {
            if (now >= _zombieSlots[i].freeAt)
            {
                double cd = ZombieAudioMinCooldown + GD.RandRange(0, ZombieAudioMaxCooldown - ZombieAudioMinCooldown);
                _zombieSlots[i] = (zombiePos, now + cd);
                return true;
            }
        }

        // tutti occupati: butto fuori il più lontano se questo zombie è più vicino
        if (playerNode == null) return false;
        int   farthest     = 0;
        float farthestDist = float.MinValue;
        for (int i = 0; i < ZombieAudioMaxSlots; i++)
        {
            float d = _zombieSlots[i].pos.DistanceTo(playerNode.GlobalPosition);
            if (d > farthestDist) { farthestDist = d; farthest = i; }
        }
        if (myDist < farthestDist)
        {
            double cd = ZombieAudioMinCooldown + GD.RandRange(0, ZombieAudioMaxCooldown - ZombieAudioMinCooldown);
            _zombieSlots[farthest] = (zombiePos, now + cd);
            return true;
        }
        return false;
    }

    // pool dedicato zombie — così gli spari non li coprono
    public void PlayZombieSfx(string path, float volumeDb = 0f, float pitch = 1f)
    {
        var stream = Load(path);
        if (stream == null) return;

        float sfxOffset = _sfxVol < 0.001f ? -80f : Mathf.LinearToDb(_sfxVol);
        var p = _zombiePool[_zombieNext % ZombiePoolSize];
        _zombieNext++;
        p.Stream     = stream;
        p.VolumeDb   = volumeDb + sfxOffset;
        p.PitchScale = pitch;
        p.Play();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private AudioStream Load(string path)
    {
        if (_cache.TryGetValue(path, out var cached)) return cached;
        if (!ResourceLoader.Exists(path))              return null;

        var s = ResourceLoader.Load<AudioStream>(path);
        if (s != null) _cache[path] = s;
        return s;
    }

    private static void SetLoop(AudioStream s, bool loop)
    {
        switch (s)
        {
            case AudioStreamOggVorbis ogg: ogg.Loop = loop; break;
            case AudioStreamMP3 mp3:       mp3.Loop = loop; break;
            case AudioStreamWav wav:
                wav.LoopMode = loop
                    ? AudioStreamWav.LoopModeEnum.Forward
                    : AudioStreamWav.LoopModeEnum.Disabled;
                break;
        }
    }
}
