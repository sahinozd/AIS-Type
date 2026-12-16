using Microsoft.Xna.Framework.Audio;

namespace AisType;

internal sealed class GameAudio : IDisposable
{
    private readonly SoundEffect fire;
    private readonly SoundEffect impact;
    private readonly SoundEffect pickup;
    private readonly SoundEffect victory;
    private readonly SoundEffect explosion;
    private readonly SoundEffect warning;
    private readonly SoundEffect menu;
    private readonly SoundEffect charge;
    private readonly SoundEffect bossFire;
    private readonly SoundEffect missile;
    private SoundEffect? music;
    private readonly SoundEffect bossMusic;
    private SoundEffectInstance? musicPlayer;
    private readonly SoundEffectInstance bossPlayer;
    private int level = -1;
    private bool muted;
    private bool bossPlaying;

    public GameAudio()
    {
        // Synthesising every sound takes seconds on one phone core, long enough for
        // Android to report the app as not responding, so the sounds are made side by side
        Func<byte[]>[] jobs =
        [
            () => TrackerAudio.Effect(ArcadeEffect.Fire),
            () => TrackerAudio.Effect(ArcadeEffect.Impact),
            () => TrackerAudio.Effect(ArcadeEffect.Pickup),
            () => TrackerAudio.Effect(ArcadeEffect.Victory),
            () => TrackerAudio.Effect(ArcadeEffect.Explosion),
            () => TrackerAudio.Effect(ArcadeEffect.Warning),
            () => TrackerAudio.Effect(ArcadeEffect.Menu),
            () => TrackerAudio.Effect(ArcadeEffect.Charge),
            () => TrackerAudio.Effect(ArcadeEffect.BossFire),
            () => TrackerAudio.Effect(ArcadeEffect.Missile),
            () => TrackerAudio.Music(0, true),
            () => TrackerAudio.Music(0, false),
        ];
        var pcm = new byte[jobs.Length][];
        Parallel.For(0, jobs.Length, i => pcm[i] = jobs[i]());

        fire = MakeSound(pcm[0]);
        impact = MakeSound(pcm[1]);
        pickup = MakeSound(pcm[2]);
        victory = MakeSound(pcm[3]);
        explosion = MakeSound(pcm[4]);
        warning = MakeSound(pcm[5]);
        menu = MakeSound(pcm[6]);
        charge = MakeSound(pcm[7]);
        bossFire = MakeSound(pcm[8]);
        missile = MakeSound(pcm[9]);
        bossMusic = MakeSound(pcm[10]);
        bossPlayer = bossMusic.CreateInstance();
        bossPlayer.IsLooped = true;
        bossPlayer.Volume = 0.55f;
        SetLevel(0, MakeSound(pcm[11]));
    }

    public void Fire() => fire.Play();
    public void Impact() => impact.Play();
    public void Pickup() => pickup.Play();
    public void Victory() => victory.Play();
    public void Explosion() => explosion.Play();
    public void Warning() => warning.Play();
    public void Menu() => menu.Play();
    public void Charge() => charge.Play();
    public void BossFire() => bossFire.Play();
    public void Missile() => missile.Play();

    public void SetMuted(bool value)
    {
        muted = value;
        if (musicPlayer != null) musicPlayer.Volume = muted ? 0 : 0.55f;
        bossPlayer.Volume = muted ? 0 : 0.55f;
    }

    public void SetLevel(int nextLevel)
    {
        if (level == nextLevel) return;
        SetLevel(nextLevel, MakeSound(TrackerAudio.Music(nextLevel, false)));
    }

    private void SetLevel(int nextLevel, SoundEffect nextMusic)
    {
        SoundEffectInstance nextPlayer = nextMusic.CreateInstance();
        nextPlayer.IsLooped = true;
        nextPlayer.Volume = muted ? 0 : 0.55f;
        musicPlayer?.Stop();
        musicPlayer?.Dispose();
        music?.Dispose();
        music = nextMusic;
        musicPlayer = nextPlayer;
        level = nextLevel;
        if (!bossPlaying) musicPlayer.Play();
    }

    public void SetBoss(bool boss)
    {
        if (bossPlaying == boss) return;
        bossPlaying = boss;
        if (boss)
        {
            musicPlayer?.Stop();
            bossPlayer.Play();
        }
        else
        {
            bossPlayer.Stop();
            musicPlayer?.Play();
        }
    }

    private static SoundEffect MakeSound(byte[] pcm) =>
        new(pcm, TrackerAudio.SampleRate, AudioChannels.Stereo);

    public void Dispose()
    {
        musicPlayer?.Stop();
        bossPlayer.Stop();
        musicPlayer?.Dispose();
        bossPlayer.Dispose();
        music?.Dispose();
        bossMusic.Dispose();
        fire.Dispose();
        impact.Dispose();
        pickup.Dispose();
        victory.Dispose();
        explosion.Dispose();
        warning.Dispose();
        menu.Dispose();
        charge.Dispose();
        bossFire.Dispose();
        missile.Dispose();
    }
}
