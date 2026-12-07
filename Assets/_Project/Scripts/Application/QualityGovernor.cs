namespace MonsterRush.Application
{
    /// <summary>
    /// Watches the frame rate during a run and says when to fall back to the Low graphics preset: the average over a whole
    /// window must be under the threshold, so a single hitch (loading, level-up) never triggers it.
    /// </summary>
    public sealed class QualityGovernor
    {
        public const float MinFps = 45f;
        public const float WindowSeconds = 5f;

        /// <summary>A longer frame is a stall (app paused, window dragged), not a rendering cost.</summary>
        public const float StallSeconds = 0.5f;

        private float _time;
        private int _frames;

        /// <summary>Feed one frame's real duration. True once per window whose average FPS was too low.</summary>
        public bool Add(float frameSeconds)
        {
            if (frameSeconds <= 0f || frameSeconds > StallSeconds)
            {
                return false;
            }

            _time += frameSeconds;
            _frames++;
            if (_time < WindowSeconds)
            {
                return false;
            }

            bool slow = _frames / _time < MinFps;
            Reset();
            return slow;
        }

        public void Reset()
        {
            _time = 0f;
            _frames = 0;
        }
    }
}
