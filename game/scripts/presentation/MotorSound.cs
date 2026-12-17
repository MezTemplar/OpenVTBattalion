using System;
using System.Buffers.Binary;
using Godot;
using OpenVTBattalion.Simulation;

namespace OpenVTBattalion.Presentation;

internal static class MotorSound
{
    private const float IdleDb = -28;
    private const float RatedDb = -13;

    public static AudioStreamPlayer CreatePlayer() => new()
    {
        Name = "MotorSound", Stream = CreateLoop(), VolumeDb = IdleDb, Autoplay = true
    };

    public static void Update(AudioStreamPlayer player, MovementState state, MovementTuning tuning, double delta)
    {
        double limit = tuning.SpeedLimit(state.Gear);
        double ratio = limit > 0 ? Math.Abs(state.Speed) / limit : 0;
        float load = (float)Math.Min(ratio, 1);
        float overspeed = (float)Math.Clamp((ratio - 1) / 0.25, 0, 1);
        float pitch = 1 + load + 0.2f * overspeed;
        float db = Mathf.Lerp(IdleDb, RatedDb, load);
        float blend = (float)(1 - Math.Exp(-delta / 0.12));
        player.PitchScale = Mathf.Lerp(player.PitchScale, pitch, blend);
        player.VolumeDb = Mathf.Lerp(player.VolumeDb, db, blend);
    }

    private static AudioStreamWav CreateLoop()
    {
        const int rate = 22050;
        const int frames = 2 * rate;
        const int guardFrames = 8;
        var pcm = new byte[(frames + guardFrames) * sizeof(short)];
        // Whole cycles over two seconds keep both the pulse and the harmonics seamless.
        for (int i = 0; i < frames; i++)
        {
            double phase = Math.Tau * i / rate;
            double pulse = 0.93 + 0.07 * Math.Sin(1.5 * phase);
            double rumble = 0.44 * Math.Sin(58 * phase) + 0.18 * Math.Sin(116 * phase) +
                0.10 * Math.Sin(174 * phase) + 0.08 * Math.Sin(87.5 * phase);
            double whine = 0.045 * Math.Sin(407 * phase) + 0.015 * Math.Sin(410 * phase);
            short sample = (short)(short.MaxValue * (pulse * rumble + whine));
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * sizeof(short)), sample);
        }
        // Godot interpolates past LoopEnd before wrapping. Supply the next samples without extending the loop.
        pcm.AsSpan(0, guardFrames * sizeof(short)).CopyTo(pcm.AsSpan(frames * sizeof(short)));
        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, Stereo = false,
            LoopMode = AudioStreamWav.LoopModeEnum.Forward, LoopBegin = 0, LoopEnd = frames, Data = pcm
        };
    }
}
