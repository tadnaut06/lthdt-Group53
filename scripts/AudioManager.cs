using System;
using Godot;

/// <summary>
/// Quản lý âm thanh BGM và SFX (tổng hợp PCM 8-bit/16-bit không cần tệp ngoài), hỗ trợ tắt/mở.
/// </summary>
public partial class AudioManager : Node
{
	private const int SampleRate = 22050;
	private const string Preferences = "user://audio.cfg";
	public int Volume { get; private set; } = 100;

	public bool IsMuted { get; private set; }

	private AudioStreamPlayer _bgmPlayer;
	private AudioStreamPlayer _sfxPlayer;
	private AudioStreamWav _sfxShoot;
	private AudioStreamWav _sfxHit;
	private AudioStreamWav _sfxPickup;
	private AudioStreamWav _sfxAlert;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		var preferences = new ConfigFile();
		if (preferences.Load(Preferences) == Error.Ok)
		{
			Volume = Math.Clamp(preferences.GetValue("audio", "volume", 100).AsInt32(), 0, 100);
			IsMuted = preferences.GetValue("audio", "muted", false).AsBool();
		}
		if (DisplayServer.GetName() == "headless") return;

		_bgmPlayer = new AudioStreamPlayer { VolumeDb = -16f };
		_sfxPlayer = new AudioStreamPlayer { VolumeDb = -8f };
		AddChild(_bgmPlayer);
		AddChild(_sfxPlayer);

		_sfxShoot = BuildTone(680f, 220f, 0.09f, square: true, gain: 0.35f);
		_sfxHit = BuildTone(180f, 55f, 0.14f, square: true, gain: 0.45f);
		_sfxPickup = BuildTone(440f, 880f, 0.16f, square: false, gain: 0.4f);
		_sfxAlert = BuildTone(520f, 780f, 0.28f, square: true, gain: 0.4f);

		_bgmPlayer.Stream = BuildLoopingBgm();
		_bgmPlayer.Play();
		ApplyVolume();
	}

	public void ToggleMute()
	{
		IsMuted = !IsMuted;
		PersistVolume();
	}

	public void SetVolume(double value)
	{
		Volume = Math.Clamp((int)value, 0, 100);
		PersistVolume();
	}

	private void PersistVolume()
	{
		ApplyVolume();
		var preferences = new ConfigFile();
		preferences.SetValue("audio", "volume", Volume);
		preferences.SetValue("audio", "muted", IsMuted);
		if (preferences.Save(Preferences) != Error.Ok) GD.PushWarning("Không lưu được âm lượng.");
	}

	private void ApplyVolume()
	{
		if (_bgmPlayer == null) return;
		float db = Mathf.LinearToDb(Math.Max(1, Volume) / 100f);
		_bgmPlayer.VolumeDb = -16f + db;
		_sfxPlayer.VolumeDb = -8f + db;
		_bgmPlayer.StreamPaused = IsMuted || Volume == 0;
		if (IsMuted || Volume == 0) _sfxPlayer.Stop();
	}

	public void PlayShoot() => PlaySfx(_sfxShoot);
	public void PlayHit() => PlaySfx(_sfxHit);
	public void PlayPickup() => PlaySfx(_sfxPickup);
	public void PlayAlert() => PlaySfx(_sfxAlert);

	private void PlaySfx(AudioStreamWav stream)
	{
		if (IsMuted || Volume == 0 || _sfxPlayer == null || stream == null) return;
		_sfxPlayer.Stream = stream;
		_sfxPlayer.Play();
	}

	private static AudioStreamWav BuildTone(float startHz, float endHz, float durationSec, bool square, float gain)
	{
		int count = Math.Max(1, (int)(SampleRate * durationSec));
		byte[] data = new byte[count * 2];
		double phase = 0.0;

		for (int i = 0; i < count; i++)
		{
			float t = (float)i / count;
			float freq = Mathf.Lerp(startHz, endHz, t);
			phase += freq / SampleRate;
			double frac = phase - Math.Floor(phase);
			float wave = square ? (frac < 0.5 ? 1f : -1f) : MathF.Sin((float)(frac * Math.Tau));
			float env = 1f - t;
			short sample = (short)(Math.Clamp(wave * env * gain, -1f, 1f) * short.MaxValue);
			data[i * 2] = (byte)(sample & 0xFF);
			data[i * 2 + 1] = (byte)((sample >> 8) & 0xFF);
		}

		return new AudioStreamWav
		{
			Format = AudioStreamWav.FormatEnum.Format16Bits,
			MixRate = SampleRate,
			Stereo = false,
			Data = data
		};
	}

	private static AudioStreamWav BuildLoopingBgm()
	{
		float[] notes = { 110f, 110f, 130.81f, 146.83f, 164.81f, 146.83f, 130.81f, 98f };
		float stepSec = 0.22f;
		int samplesPerNote = (int)(SampleRate * stepSec);
		int total = samplesPerNote * notes.Length;
		byte[] data = new byte[total * 2];
		double phase = 0.0;

		for (int n = 0; n < notes.Length; n++)
		{
			float freq = notes[n];
			for (int i = 0; i < samplesPerNote; i++)
			{
				int idx = n * samplesPerNote + i;
				phase += freq / SampleRate;
				double frac = phase - Math.Floor(phase);
				float wave = frac < 0.35 ? 0.8f : -0.8f;
				float env = 1f - ((float)i / samplesPerNote) * 0.45f;
				short sample = (short)(wave * env * 0.16f * short.MaxValue);
				data[idx * 2] = (byte)(sample & 0xFF);
				data[idx * 2 + 1] = (byte)((sample >> 8) & 0xFF);
			}
		}

		return new AudioStreamWav
		{
			Format = AudioStreamWav.FormatEnum.Format16Bits,
			MixRate = SampleRate,
			Stereo = false,
			LoopMode = AudioStreamWav.LoopModeEnum.Forward,
			LoopEnd = total,
			Data = data
		};
	}
}
