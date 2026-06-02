using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Core
{
    public enum GameState
    {
        None = 0,
        Menu = 1,
        Loading = 2,
        Playing = 3,
        Paused = 4,
        WaveComplete = 5,
        Victory = 6,
        Defeat = 7
    }
}
