using System.Globalization;
using RacingGame.Gameplay.Components;
using RacingGame.Gameplay.Race;

namespace RacingGame.Gameplay.GameFramework;

public sealed class RaceGameMode : GameplayMode
{
	private readonly List<float> _completedLapTimesSeconds = [];

	public string PlayerName { get; private set; } = "Player One";

	public string SelectedCarName { get; private set; } = "Prototype Car";

	public string SelectedTrackName { get; private set; } = "Prototype Track";

	internal VehicleDrivingMode DrivingMode { get; private set; } = VehicleDrivingMode.Arcade;

	public DateTimeOffset? StartedAtUtc { get; private set; }

	public int TotalLaps { get; private set; } = 2;

	public int CompletedLaps { get; private set; }

	public int TotalCheckpoints { get; private set; }

	public int NextCheckpointIndex { get; private set; }

	/// <summary>The length of the start countdown, in seconds.</summary>
	public const float CountdownStartSeconds = 3.0f;

	public float CountdownSecondsRemaining { get; private set; } = CountdownStartSeconds;

	/// <summary>
	/// Automation only (the chase view capture): while set, the countdown stays at this value and does not run, so the car
	/// stays on the grid and the chase camera stays at the matching moment of the start. Cleared by <see cref="Configure"/>.
	/// </summary>
	internal float? CountdownHoldSeconds { get; set; }

	public float StartBannerSecondsRemaining { get; private set; }

	public float RaceTimeSeconds { get; private set; }

	public float CurrentLapTimeSeconds { get; private set; }

	public float? LastLapTimeSeconds { get; private set; }

	public float? BestLapTimeSeconds { get; private set; }

	public IReadOnlyList<float> CompletedLapTimesSeconds => _completedLapTimesSeconds;

	public bool IsRaceFinished { get; private set; }

	public bool IsPaused { get; private set; }

	/// <summary>
	/// Copied from <see cref="RaceFrontEndState.PinScreenAnimations"/> by <see cref="Configure"/>: under the UI capture the
	/// chase camera's finish orbit holds a fixed pose, so that two runs give the same race-finished image (ADR-0009).
	/// </summary>
	internal bool PinScreenAnimations { get; private set; }

	internal void Configure(RaceFrontEndState state)
	{
		PlayerName = state.PlayerName;
		SelectedCarName = RaceFrontEndCatalog.Cars[state.SelectedCarIndex].Name;
		SelectedTrackName = RaceFrontEndCatalog.Tracks[state.SelectedTrackIndex].Name;
		DrivingMode = state.SelectedDrivingMode;
		TotalLaps = ParseLapCount(RaceFrontEndCatalog.Tracks[state.SelectedTrackIndex].Laps);
		CompletedLaps = 0;
		NextCheckpointIndex = 0;
		CountdownSecondsRemaining = CountdownStartSeconds;
		CountdownHoldSeconds = null;
		StartBannerSecondsRemaining = 0.0f;
		RaceTimeSeconds = 0.0f;
		CurrentLapTimeSeconds = 0.0f;
		LastLapTimeSeconds = null;
		BestLapTimeSeconds = null;
		_completedLapTimesSeconds.Clear();
		IsRaceFinished = false;
		IsPaused = false;
		PinScreenAnimations = state.PinScreenAnimations;
	}

	public override void Start()
	{
		StartedAtUtc ??= DateTimeOffset.UtcNow;
	}

	public override GameplayResult EvaluateResult()
	{
		return IsRaceFinished ? GameplayResult.Success : GameplayResult.Running;
	}

	public void ConfigureCheckpointCount(int checkpointCount)
	{
		TotalCheckpoints = Math.Max(1, checkpointCount);
		NextCheckpointIndex = 0;
	}

	public void UpdateCountdown(float elapsedTime)
	{
		if (StartBannerSecondsRemaining > 0f)
		{
			StartBannerSecondsRemaining = Math.Max(0f, StartBannerSecondsRemaining - elapsedTime);
		}

		if (CountdownHoldSeconds is { } heldSeconds)
		{
			CountdownSecondsRemaining = heldSeconds;
			return;
		}

		if (IsRaceFinished || CountdownSecondsRemaining <= 0f)
		{
			return;
		}

		float previousCountdown = CountdownSecondsRemaining;
		CountdownSecondsRemaining = Math.Max(0f, CountdownSecondsRemaining - elapsedTime);
		if (previousCountdown > 0f && CountdownSecondsRemaining <= 0f)
		{
			StartBannerSecondsRemaining = 0.85f;
		}
	}

	public void UpdateRaceClock(float elapsedTime)
	{
		if (IsRaceFinished || IsPaused || CountdownSecondsRemaining > 0f)
		{
			return;
		}

		RaceTimeSeconds += elapsedTime;
		CurrentLapTimeSeconds += elapsedTime;
	}

	public void TogglePause()
	{
		if (IsRaceFinished || CountdownSecondsRemaining > 0f)
		{
			return;
		}

		IsPaused = !IsPaused;
	}

	public void RegisterCheckpointPass()
	{
		if (IsRaceFinished || TotalCheckpoints <= 0)
		{
			return;
		}

		NextCheckpointIndex++;
		if (NextCheckpointIndex < TotalCheckpoints)
		{
			return;
		}

		NextCheckpointIndex = 0;
		CommitLapTime(CurrentLapTimeSeconds);
		CompletedLaps++;
		if (CompletedLaps >= TotalLaps)
		{
			IsRaceFinished = true;
			return;
		}

		CurrentLapTimeSeconds = 0f;
	}

	internal void CompleteRaceForAutomation()
	{
		if (IsRaceFinished)
		{
			return;
		}

		CommitLapTime(CurrentLapTimeSeconds);
		CompletedLaps = TotalLaps;
		NextCheckpointIndex = 0;
		IsRaceFinished = true;
	}

	private void CommitLapTime(float lapTimeSeconds)
	{
		if (lapTimeSeconds <= 0f)
		{
			return;
		}

		LastLapTimeSeconds = lapTimeSeconds;
		_completedLapTimesSeconds.Add(lapTimeSeconds);
		if (!BestLapTimeSeconds.HasValue || lapTimeSeconds < BestLapTimeSeconds.Value)
		{
			BestLapTimeSeconds = lapTimeSeconds;
		}
	}

	private static int ParseLapCount(string lapsLabel)
	{
		string[] tokens = lapsLabel.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (tokens.Length > 0
			&& int.TryParse(tokens[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int totalLaps))
		{
			return Math.Max(1, totalLaps);
		}

		return 2;
	}
}