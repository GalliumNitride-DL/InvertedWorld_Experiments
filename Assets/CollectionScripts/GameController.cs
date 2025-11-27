using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;

using System;

namespace DLFC
{
    public enum DeathCause
    {
        Obstacle,
        Water,
        Air,
        Custom
    }

    public enum GameState
    {
        SelectingSkins,
        WaitingStart,
        WaitingAudio,
        Playing,
        WaitingRespawn,
        WaitingContinue,
        Failed,
        Completed
    }

    public enum Priority
    {
        Monitor
    }

    public class LineTurnEventArgs
    {
        public bool canceled;
    }

    public class GameStateChangeEventArgs
    {
        public bool canceled;
        public GameState newState;
    }

    public class OnStateChange
    {
        public void AddListener(Action<GameStateChangeEventArgs> unityEvent, Priority priority) {}
        public void RemoveListener(Action<GameStateChangeEventArgs> unityEvent, Priority priority) {}
    }

    public class OnLineTurn
    {
        public void AddListener(Action<LineTurnEventArgs> unityEvent, Priority priority) {}
        public void RemoveListener(Action<LineTurnEventArgs> unityEvent, Priority priority) {}
    }

    public partial class GameController : MonoBehaviour
    {
        public static GameController Instance;
        public OnStateChange OnStateChange;
        public OnLineTurn OnLineTurn;
        public int Percentage;
    }
}