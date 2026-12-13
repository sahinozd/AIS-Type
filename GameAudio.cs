using Microsoft.Xna.Framework.Audio;

namespace AisType;

internal sealed class GameAudio : IDisposable
{
    private readonly SoundEffect fire = MakeEffect(ArcadeEffect.Fire);
    private readonly SoundEffect impact = MakeEffect(ArcadeEffect.Impact);
    private readonly SoundEffect pickup = MakeEffect(ArcadeEffect.Pickup);
    private readonly SoundEffect victory = MakeEffect(ArcadeEffect.Victory);
    private readonly SoundEffect explosion = MakeEffect(ArcadeEffect.Explosion);
    private readonly SoundEffect warning = MakeEffect(ArcadeEffect.Warning);
    private readonly SoundEffect menu = MakeEffect(ArcadeEffect.Menu);
    private readonly SoundEffect charge = MakeEffect(ArcadeEffect.Charge);
    private readonly SoundEffect bossFire = MakeEffect(ArcadeEffect.BossFire);
    private readonly SoundEffect missile = MakeEffect(ArcadeEffect.Missile);
    private SoundEffect? music;
    private readonly SoundEffect bossMusic = MakeMusic(0, true);
    private SoundEffectInstance? musicPlayer;
    private readonly SoundEffectInstance bossPlayer;
    private int level = -1;
    private bool muted;
    private bool bossPlaying;

    public GameAudio()
    {
        bossPlayer = bossMusic.CreateInstance();
        bossPlayer.IsLooped = true;
        bossPlayer.Volume = 0.55f;
        SetLevel(0);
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
        SoundEffect nextMusic = MakeMusic(nextLevel, false);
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

    private static SoundEffect MakeMusic(int level, bool boss) =>
        new(TrackerAudio.Music(level, boss), TrackerAudio.SampleRate, AudioChannels.Stereo);

    private static SoundEffect MakeEffect(ArcadeEffect effect) =>
        new(TrackerAudio.Effect(effect), TrackerAudio.SampleRate, AudioChannels.Stereo);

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
