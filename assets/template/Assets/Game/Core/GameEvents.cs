using System;
using UnityEngine;

namespace __NS__.Core
{
    public enum GameScreen { Boot, Home, Playing, Paused, Results }

    /// <summary>Bus kejadian. Hanya Gameplay yang memanggil Raise*; suara, efek, dan UI cukup berlangganan.</summary>
    public static class GameEvents
    {
        public static event Action<LevelDefinition> LevelStarted;
        public static event Action LevelFinished, Boosted;
        public static event Action<GameScreen> ScreenChanged;
        public static void RaiseLevelStarted(LevelDefinition l) => LevelStarted?.Invoke(l);
        public static void RaiseLevelFinished() => LevelFinished?.Invoke();
        public static void RaiseBoosted() => Boosted?.Invoke();
        public static void RaiseScreenChanged(GameScreen s) => ScreenChanged?.Invoke(s);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() { LevelStarted = null; LevelFinished = Boosted = null; ScreenChanged = null; }
    }
}
