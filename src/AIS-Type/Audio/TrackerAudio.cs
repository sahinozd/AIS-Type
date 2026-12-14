namespace AisType;

internal enum ArcadeEffect { Fire, Impact, Pickup, Victory, Explosion, Warning, Menu, Charge, BossFire, Missile }

// Original tracker-inspired instruments and patterns, rendered offline into stereo PCM.
internal static class TrackerAudio
{
    public const int SampleRate = 44100;
    private const float Tau = MathF.PI * 2;
    private enum Instrument { Lead, Arp, Bass, Pad, Brass, Square, Bell, Strings }

    private readonly record struct Song(
        int Tempo, int Tonic, int[] ChordOffsets, int[] Thirds, int[] Motif, Instrument LeadVoice, bool FourOnFloor);

    // One war anthem per mission: heroic, tense, minor-key progressions with martial drive
    private static readonly Song[] Songs =
    [
        new(128, 40, [0, 8, 10, 7, 0, 8, 5, 7], [3, 4, 4, 3, 3, 4, 3, 4],
            [7, -1, 8, 9, 7, -1, 4, -1, 5, 7, 9, 11, 9, -1, 7, -1], Instrument.Brass, false),
        new(140, 36, [0, 10, 8, 10, 0, 8, 3, 7], [3, 4, 4, 4, 3, 4, 4, 4],
            [0, 4, 7, -1, 9, 7, 4, 2, 0, 4, 7, 9, 10, 9, 7, -1], Instrument.Lead, true),
        new(122, 33, [0, 8, 3, 10, 0, 5, 7, 7], [3, 4, 4, 4, 3, 3, 3, 4],
            [7, -1, 5, 4, 2, -1, 4, 5, 7, 8, 7, 5, 4, -1, 2, -1], Instrument.Square, false),
        new(148, 38, [0, 10, 8, 7, 0, 3, 5, 7], [3, 4, 4, 4, 3, 4, 3, 4],
            [0, 2, 4, 7, -1, 7, 9, 7, 11, -1, 9, 7, 5, 4, 2, -1], Instrument.Brass, true),
        new(134, 41, [0, 8, 10, 5, 0, 8, 10, 7], [3, 4, 4, 3, 3, 4, 4, 4],
            [7, 9, 11, -1, 9, 7, 9, -1, 4, 5, 7, -1, 9, 8, 7, -1], Instrument.Lead, false),
        new(152, 35, [0, 1, 0, 7, 0, 8, 1, 7], [3, 4, 3, 4, 3, 4, 4, 4],
            [0, -1, 7, -1, 5, -1, 4, 2, 0, -1, 8, 7, 5, -1, 4, -1], Instrument.Square, true),
        new(126, 43, [0, 8, 3, 7, 0, 10, 8, 7], [3, 4, 4, 4, 3, 4, 4, 4],
            [4, 7, 9, -1, 11, 9, 7, 4, 2, 4, 5, 7, 9, -1, 7, -1], Instrument.Brass, false),
        new(138, 34, [0, 5, 10, 7, 0, 5, 3, 10], [3, 3, 4, 4, 3, 3, 4, 4],
            [0, 2, 4, -1, 7, 4, 2, 0, 5, 4, 2, -1, 4, 2, 0, -1], Instrument.Square, true),
        new(144, 37, [0, 8, 10, 0, 8, 10, 7, 0], [3, 4, 4, 3, 4, 4, 4, 3],
            [7, -1, 9, -1, 11, -1, 9, 7, 8, 9, 11, 9, 7, -1, 4, -1], Instrument.Lead, true),
        new(156, 40, [0, 8, 10, 7, 0, 8, 5, 7], [3, 4, 4, 4, 3, 4, 3, 4],
            [0, 4, 7, -1, 9, 7, 11, -1, 7, 9, 11, 9, 7, 4, 2, -1], Instrument.Brass, true)
    ];

    private static readonly Song BossSong = new(150, 38, [0, 1, 0, 6, 0, 8, 1, 7], [3, 4, 3, 3, 3, 4, 4, 3],
        [0, -1, 5, 4, 7, -1, 4, 2, 0, -1, 7, 5, 4, 2, 0, -1], Instrument.Square, true);

    public static byte[] Music(int level, bool boss)
    {
        if (level < 0 || level >= Levels.All.Length) throw new ArgumentOutOfRangeException(nameof(level));
        Song song = boss ? BossSong : Songs[level];
        float step = 60f / song.Tempo / 4;
        const int steps = 128;
        var mix = new Mix((int)(SampleRate * step * steps));
        for (int bar = 0; bar < 8; bar++)
        {
            float start = bar * 16 * step;
            int third = song.Thirds[bar];
            int root = song.Tonic + song.ChordOffsets[bar];
            // Minor chords use the dark minor sixth so melodies stay tense, not cheerful
            int sixth = third == 3 ? 8 : 9;
            int[] scale = [0, 2, third, 5, 7, sixth, 10, 12, 14, 12 + third, 16, 19];
            bool chorus = bar >= 4;

            // String section carries the harmony, wide in the stereo field
            mix.Note(start, step * 15.8f, root + 12, Instrument.Strings, 0.055f, -0.6f);
            mix.Note(start, step * 15.8f, root + 12 + third, Instrument.Strings, 0.042f, 0.6f);
            mix.Note(start, step * 15.8f, root + 19, Instrument.Strings, 0.035f, -0.2f);
            mix.Note(start, step * 15.8f, root + 24, Instrument.Strings, 0.022f, 0.3f);

            // Brass hits lift the chorus; the boss gets them from the first bar
            if (chorus || boss)
                foreach (int hit in new[] { 0, 10 })
                {
                    mix.Note(start + hit * step, step * 2.4f, root + 24, Instrument.Brass, 0.065f, -0.25f);
                    mix.Note(start + hit * step, step * 2.4f, root + 24 + third, Instrument.Brass, 0.05f, 0.25f);
                    mix.Note(start + hit * step, step * 2.4f, root + 31, Instrument.Brass, 0.04f, 0);
                }

            // Driving eighth-note bass with octave pops
            int[] bassLine = [0, 0, 12, 0, 0, 7, 12, 7];
            for (int i = 0; i < 8; i++)
                mix.Note(start + i * 2 * step, step * 1.6f, root + bassLine[i],
                    Instrument.Bass, boss ? 0.21f : 0.19f, -0.15f);

            // Low, restrained arpeggio keeps motion without sounding cheerful
            int[] arpLine = [0, 7, 12, 12 + third, 19, 12 + third, 12, 7];
            for (int i = 0; i < 16; i++)
                mix.Note(start + i * step, step * 0.9f, root + 12 + arpLine[i % 8],
                    Instrument.Bell, chorus ? 0.04f : 0.03f, 0.6f);

            // Lead melody from the mission motif, with a harmony line in the chorus
            for (int i = 0; i < 8; i++)
            {
                int motifIndex = (bar % 2) * 8 + i;
                int idx = song.Motif[motifIndex];
                if (idx < 0) continue;
                int next = i + 1;
                while (next < 8 && song.Motif[(bar % 2) * 8 + next] < 0) next++;
                float duration = step * Math.Min((next - i) * 2, 4) * 0.9f;
                int note = root + 24 + scale[idx];
                mix.Note(start + i * 2 * step, duration, note, song.LeadVoice, boss ? 0.2f : 0.18f, -0.35f);
                if (chorus)
                    mix.Note(start + i * 2 * step, duration, root + 24 + scale[Math.Min(11, idx + 2)],
                        song.LeadVoice, 0.09f, 0.45f);
            }
        }
        mix.Echo((int)(SampleRate * step * 3), 0.16f);
        mix.Echo((int)(SampleRate * step * 5), 0.08f);
        for (int bar = 0; bar < 8; bar++)
        {
            bool chorus = bar >= 4;
            for (int i = 0; i < 16; i++)
            {
                float t = (bar * 16 + i) * step;
                if (i == 0 && bar % 4 == 0) mix.Drum(t, 1.1f, DrumKind.Crash, 0.16f);
                bool kick = song.FourOnFloor
                    ? i % 4 == 0 || (boss && i == 14)
                    : i is 0 or 8 || (i == 7 && bar % 2 == 1) || (i == 10 && chorus);
                if (kick) mix.Drum(t, 0.24f, DrumKind.Kick, 0.38f);
                if (i is 4 or 12) mix.Drum(t, 0.23f, DrumKind.Snare, 0.23f);
                // Martial snare ticks give the marching, war-like pulse
                if (i % 4 == 3) mix.Drum(t, 0.12f, DrumKind.Snare, chorus ? 0.08f : 0.055f);
                if (chorus && i == 15) mix.Drum(t, 0.18f, DrumKind.Snare, 0.08f);
                if (i is 2 or 10) mix.Drum(t, 0.16f, DrumKind.Tom, 0.1f, 0.7f);
                if (bar % 4 == 3 && i >= 12)
                    mix.Drum(t, 0.2f, DrumKind.Tom, 0.26f, 1.6f - (i - 12) * 0.3f);
                if (i % 2 == 0 || ((boss || chorus) && i % 4 == 3))
                    mix.Drum(t, 0.055f, DrumKind.Hat, i % 4 == 2 ? 0.07f : 0.045f);
            }
        }
        return mix.Pcm(fadeLoop: true);
    }

    public static byte[] Effect(ArcadeEffect effect)
    {
        float duration = effect switch
        {
            ArcadeEffect.Fire => 0.14f, ArcadeEffect.Impact => 0.45f,
            ArcadeEffect.Pickup => 0.6f, ArcadeEffect.Victory => 2.1f,
            ArcadeEffect.Explosion => 0.95f, ArcadeEffect.Warning => 0.9f,
            ArcadeEffect.Menu => 0.2f, ArcadeEffect.Charge => 0.6f,
            ArcadeEffect.BossFire => 0.24f,
            ArcadeEffect.Missile => 0.4f,
            _ => throw new ArgumentOutOfRangeException(nameof(effect))
        };
        var mix = new Mix((int)(SampleRate * duration));
        switch (effect)
        {
            case ArcadeEffect.Fire:
                mix.Sweep(0, 0.12f, 1200, 220, 0.25f, 0.05f, 0.2f);
                mix.Sweep(0, 0.05f, 2600, 1300, 0.09f, 0.1f, -0.1f);
                break;
            case ArcadeEffect.Impact:
                mix.Drum(0, 0.35f, DrumKind.Explosion, 0.34f);
                mix.Drum(0, 0.25f, DrumKind.Tom, 0.3f, 0.7f);
                mix.Sweep(0, 0.3f, 190, 48, 0.25f, 0.25f, 0);
                break;
            case ArcadeEffect.Pickup:
                for (int i = 0; i < 4; i++)
                    mix.Note(i * 0.06f, 0.34f, new[] { 76, 80, 83, 88 }[i], Instrument.Bell, 0.24f, (i - 1.5f) * 0.25f);
                break;
            case ArcadeEffect.Victory:
                int[] fanfare = [64, 67, 71, 76, 79, 83];
                for (int i = 0; i < fanfare.Length; i++)
                    mix.Note(i * 0.12f, i == fanfare.Length - 1 ? 0.5f : 0.3f,
                        fanfare[i], Instrument.Brass, 0.2f, i % 2 == 0 ? -0.3f : 0.3f);
                // Closing heroic chord
                foreach ((int note, float pan) in new[] { (64, -0.4f), (71, 0.4f), (76, -0.15f), (79, 0.15f), (83, 0f) })
                    mix.Note(0.75f, 1.2f, note, Instrument.Brass, 0.11f, pan);
                mix.Drum(0, 0.22f, DrumKind.Kick, 0.3f);
                mix.Drum(0.75f, 1.2f, DrumKind.Crash, 0.14f);
                break;
            case ArcadeEffect.Explosion:
                mix.Drum(0, 0.75f, DrumKind.Explosion, 0.45f);
                mix.Drum(0, 0.5f, DrumKind.Tom, 0.3f, 0.5f);
                mix.Sweep(0, 0.6f, 110, 26, 0.34f, 0.2f, -0.2f);
                break;
            case ArcadeEffect.Warning:
                for (int i = 0; i < 3; i++)
                {
                    mix.Sweep(i * 0.25f, 0.19f, 620, 400, 0.22f, 0.05f, i % 2 == 0 ? -0.25f : 0.25f);
                    mix.Sweep(i * 0.25f, 0.19f, 624, 403, 0.14f, 0.05f, i % 2 == 0 ? 0.25f : -0.25f);
                }
                break;
            case ArcadeEffect.Menu:
                mix.Note(0, 0.18f, 83, Instrument.Bell, 0.2f, 0);
                break;
            case ArcadeEffect.Charge:
                mix.Sweep(0, 0.5f, 1050, 95, 0.38f, 0.22f, -0.15f);
                mix.Drum(0.03f, 0.36f, DrumKind.Explosion, 0.22f);
                break;
            case ArcadeEffect.BossFire:
                mix.Sweep(0, 0.2f, 420, 95, 0.2f, 0.16f, 0.35f);
                mix.Sweep(0, 0.1f, 900, 300, 0.1f, 0.2f, -0.2f);
                break;
            case ArcadeEffect.Missile:
                mix.Sweep(0, 0.34f, 240, 760, 0.25f, 0.32f, -0.2f);
                mix.Drum(0, 0.25f, DrumKind.Explosion, 0.15f);
                break;
        }
        return mix.Pcm(fadeLoop: false);
    }

    private enum DrumKind { Kick, Snare, Hat, Explosion, Crash, Tom }

    private sealed class Mix(int frames)
    {
        private readonly float[] samples = new float[frames * 2];

        private void Add(int frame, float value, float pan)
        {
            if (frame >= frames) return;
            samples[frame * 2] += value * (pan > 0 ? 1 - pan * 0.65f : 1);
            samples[frame * 2 + 1] += value * (pan < 0 ? 1 + pan * 0.65f : 1);
        }

        public void Note(float start, float duration, int note, Instrument instrument, float volume, float pan)
        {
            int first = (int)(start * SampleRate), length = (int)(duration * SampleRate);
            float hz = 440 * MathF.Pow(2, (note - 69) / 12f);
            float detune = instrument switch
            {
                Instrument.Strings => 1.007f,
                Instrument.Brass => 1.0035f,
                Instrument.Pad => 1.005f,
                _ => 0
            };
            double phase = 0, phase2 = 0;
            for (int i = 0; i < length && first + i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float vibrato = instrument switch
                {
                    Instrument.Lead => 1 + 0.006f * MathF.Sin(Tau * 5.3f * t),
                    Instrument.Brass => 1 + 0.005f * Math.Min(1, t * 3) * MathF.Sin(Tau * 4.6f * t),
                    _ => 1
                };
                phase += Tau * hz * vibrato / SampleRate;
                float p = (float)phase;
                float attack = Math.Min(1, t / (instrument switch
                {
                    Instrument.Pad => 0.11f, Instrument.Strings => 0.14f,
                    Instrument.Brass => 0.045f, Instrument.Bell => 0.004f, _ => 0.008f
                }));
                float release = Math.Min(1, (duration - t) / (instrument switch
                {
                    Instrument.Pad => 0.12f, Instrument.Strings => 0.15f,
                    Instrument.Brass => 0.05f, _ => 0.035f
                }));
                float decay = instrument switch
                {
                    Instrument.Arp => MathF.Exp(-t * 5),
                    Instrument.Bell => MathF.Exp(-t * 7),
                    Instrument.Bass => 0.55f + 0.45f * MathF.Exp(-t * 8),
                    Instrument.Lead => 0.75f + 0.25f * MathF.Exp(-t * 4),
                    Instrument.Brass => 0.8f + 0.2f * MathF.Exp(-t * 3),
                    Instrument.Square => 0.75f + 0.25f * MathF.Exp(-t * 4),
                    _ => 1
                };
                float wave = Voice(instrument, p);
                if (detune > 0)
                {
                    phase2 += Tau * hz * detune * vibrato / SampleRate;
                    wave = 0.5f * (wave + Voice(instrument, (float)phase2));
                }
                Add(first + i, wave * attack * release * decay * volume, pan);
            }
        }

        private static float Voice(Instrument instrument, float p) => instrument switch
        {
            Instrument.Lead => 0.68f * MathF.Sin(p) + 0.22f * MathF.Sin(2 * p) + 0.1f * MathF.Sin(3 * p),
            Instrument.Arp => 0.65f * MathF.Sin(p) + 0.25f * MathF.Sin(2 * p) + 0.1f * MathF.Sin(4 * p),
            Instrument.Bass => 0.72f * MathF.Sin(p) + 0.2f * MathF.Sin(2 * p) + 0.08f * MathF.Sin(3 * p),
            // Saw-like stack for a heroic brass section
            Instrument.Brass => 0.46f * MathF.Sin(p) + 0.3f * MathF.Sin(2 * p) + 0.2f * MathF.Sin(3 * p)
                + 0.14f * MathF.Sin(4 * p) + 0.1f * MathF.Sin(5 * p),
            // Hollow square for driving chiptune-style leads
            Instrument.Square => 0.62f * MathF.Sin(p) + 0.21f * MathF.Sin(3 * p) + 0.12f * MathF.Sin(5 * p),
            // Bell partials for the sparkling arpeggio
            Instrument.Bell => 0.6f * MathF.Sin(p) + 0.25f * MathF.Sin(3.01f * p) + 0.15f * MathF.Sin(4.2f * p),
            // Detuned saw pair for the string section
            Instrument.Strings => 0.5f * MathF.Sin(p) + 0.26f * MathF.Sin(2 * p) + 0.15f * MathF.Sin(3 * p)
                + 0.09f * MathF.Sin(4 * p),
            _ => 0.65f * MathF.Sin(p) + 0.2f * MathF.Sin(p * 1.005f) + 0.15f * MathF.Sin(2 * p)
        };

        public void Drum(float start, float duration, DrumKind kind, float volume, float pitch = 1)
        {
            int first = (int)(start * SampleRate), length = (int)(duration * SampleRate);
            uint noise = (uint)(first + 0x1234567);
            float filtered = 0;
            for (int i = 0; i < length && first + i < frames; i++)
            {
                float t = i / (float)SampleRate;
                noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
                float raw = (noise & 0xffff) / 32767.5f - 1;
                filtered += (raw - filtered) * (kind is DrumKind.Explosion or DrumKind.Crash ? 0.08f : 0.35f);
                float envelope = MathF.Exp(-t * (kind switch
                {
                    DrumKind.Kick => 20, DrumKind.Snare => 20, DrumKind.Hat => 80,
                    DrumKind.Crash => 4.5f, DrumKind.Tom => 13, _ => 5
                }));
                float tone = MathF.Sin(Tau * (45 * t + 6 * (1 - MathF.Exp(-t * 35))));
                float wave = kind switch
                {
                    DrumKind.Kick => tone,
                    DrumKind.Snare => filtered * 1.4f + 0.4f * MathF.Sin(Tau * 185 * t),
                    DrumKind.Hat => raw - filtered,
                    DrumKind.Crash => (raw - filtered * 0.6f) * 0.9f,
                    DrumKind.Tom => MathF.Sin(Tau * (95 * pitch * t + 9 * pitch * (1 - MathF.Exp(-t * 22)))),
                    _ => filtered * 1.7f + 0.3f * tone
                };
                float fade = Math.Min(1, (duration - t) / 0.012f);
                Add(first + i, wave * envelope * fade * volume, kind == DrumKind.Hat ? 0.5f : kind == DrumKind.Crash ? -0.3f : 0);
            }
        }

        public void Sweep(float start, float duration, float from, float to, float volume, float noiseAmount, float pan)
        {
            int first = (int)(start * SampleRate), length = (int)(duration * SampleRate);
            uint noise = 0x79374;
            double phase = 0;
            float filtered = 0;
            for (int i = 0; i < length && first + i < frames; i++)
            {
                float t = i / (float)length;
                phase += Tau * (from + (to - from) * t) / SampleRate;
                noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
                filtered += ((noise & 0xffff) / 32767.5f - 1 - filtered) * 0.15f;
                float wave = 0.7f * MathF.Sin((float)phase) + 0.3f * MathF.Sin((float)phase * 2);
                float envelope = Math.Min(1, i / (SampleRate * 0.006f)) * MathF.Pow(1 - t, 1.5f);
                Add(first + i, (wave + filtered * noiseAmount) * envelope * volume, pan);
            }
        }

        public void Echo(int delay, float amount)
        {
            float[] dry = (float[])samples.Clone();
            for (int i = 0; i < frames; i++)
            {
                int source = (i - delay + frames) % frames;
                samples[i * 2] += dry[source * 2 + 1] * amount;
                samples[i * 2 + 1] += dry[source * 2] * amount;
            }
        }

        public byte[] Pcm(bool fadeLoop)
        {
            var pcm = new byte[samples.Length * 2];
            for (int i = 0; i < frames; i++)
            {
                float fade = fadeLoop ? Math.Min(1, Math.Min(i, frames - 1 - i) / (SampleRate * 0.008f)) : 1;
                for (int channel = 0; channel < 2; channel++)
                {
                    short value = (short)(MathF.Tanh(samples[i * 2 + channel]) * fade * short.MaxValue);
                    int offset = (i * 2 + channel) * 2;
                    pcm[offset] = (byte)value;
                    pcm[offset + 1] = (byte)(value >> 8);
                }
            }
            return pcm;
        }
    }
}
