using System;
using System.Collections.Generic;
using UnityEngine;

namespace BubbleShooter
{
    [Serializable]
    public struct BubbleSnapshot
    {
        public int row;
        public int col;
        public BubbleColor color;
        public PowerType power;
        public ObstacleType obstacle;
        public int hitPoints;
        public float movePhase;
    }

    [Serializable]
    public struct CannonBubbleSnapshot
    {
        public BubbleColor color;
        public PowerType power;
    }

    /// <summary>
    /// Immutable snapshot of the entire game state captured right BEFORE a shot is fired.
    /// Includes UnityEngine.Random.State so undoing never rerolls luck.
    /// </summary>
    [Serializable]
    public class GameSnapshot
    {
        public GameState state;
        public int parityOffset;
        public int dropCounter;
        public List<BubbleSnapshot> gridBubbles;
        public CannonBubbleSnapshot currentBubble;
        public CannonBubbleSnapshot nextBubble;

        // PowerManager state
        public int shotsSinceLastPower;
        public float powerCharge;
        public bool powerChargeReady;
        public PowerType lastGivenPower;

        // Anti-exploit RNG state
        public UnityEngine.Random.State rngState;
    }
}
