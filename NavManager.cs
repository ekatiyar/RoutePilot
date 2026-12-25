using System;
using GTA;

namespace NavAi
{
    public class NavigationManager
    {
        private readonly AudioPlayer audio = new AudioPlayer();
        private enum Stage { None, Advance, Final }
        private Stage stage;
        private int turn, pending, since, lastCorrection, readyAt, lastSpoken;
        private GTA.Math.Vector3? corner;
        private int lastSeen;
        private float lastDistance, finalDistance, finalSpeed;
        internal bool Basic { set => audio.Basic = value; }
        public bool HasPreviousTurn => turn != 0;
        internal string LastClip { get; private set; }

        public void Update(NavigationInfo info, float speed, float lead = 3.35f)
        {
            LastClip = null;
            if (info == null || !(info.Distance >= 0) || float.IsInfinity(info.Distance)) return;
            int now = Game.GameTime;
            int code = info.Direction;
            float d = info.Distance;
            if (pending != code) { pending = code; since = now; }

            // Brief routing errors must not reset an approaching turn.
            if (code == 1 || code == 8)
            {
                if (now >= readyAt && now-since >= 3500 && now-lastCorrection >= 20000 && speed > 2 && turn != code)
                {
                    Say("re_calculating");
                    lastCorrection = now;
                    turn = code;
                    stage = Stage.None;
                }
                return;
            }
            if (code != 3 && code != 4) return;
            if (code != turn && (turn == 3 || turn == 4) &&
                now-since < (d <= speed * 4 ? 200 : 500)) return;

            bool different = corner.HasValue && info.Corner.HasValue &&
                !Landmarks.Close(corner.Value, info.Corner.Value);
            bool jumped = d > lastDistance + 35 && (stage == Stage.Final || lastDistance <= 45);
            bool missingCorner = !corner.HasValue || !info.Corner.HasValue;
            bool newApproach = now-lastSeen > 6000 && d > lastDistance + 10;
            if (turn != code || different || (missingCorner && (jumped || newApproach)))
            {
                turn = code;
                stage = Stage.None;
                corner = null;
                finalDistance = 0;
            }
            if (info.Corner.HasValue) corner = info.Corner;
            lastSeen = now;
            lastDistance = d;
            if (speed < 1) return;
            string name = code == 3 ? "turn_left" : "turn_right";

            float movingLead = lead * (0.6f + 0.4f * Math.Min(1f, speed / 22f));
            float final = Math.Max(9, Math.Min(145, speed * movingLead));
            if (d <= final)
            {
                if (stage != Stage.Final && now >= readyAt)
                {
                    if (stage == Stage.Advance && (now - lastSpoken < 2600 || d < speed * 1.25f)) return;
                    Say(name);
                    finalDistance = d;
                    finalSpeed = speed;
                    stage = Stage.Final;
                }
                else if (stage == Stage.Final && finalDistance >= 50 && d <= 22 &&
                         d >= speed && speed < finalSpeed * 0.55f && now - lastSpoken >= 6500)
                {
                    Say(name);
                    finalDistance = 0;
                }
                return;
            }
            if (now < readyAt || stage != Stage.None || d > speed * 11) return;

            // Leave enough time to hear the direction before the short turn call.
            if (d > speed * 4f && d >= 75 && d <= 125)
            {
                Say(name + "_100");
                stage = Stage.Advance;
            }
            else if (d >= 240 && d <= 315 && d >= speed * 4f)
            {
                Say(name + "_300");
                stage = Stage.Advance;
            }
        }

        private void Say(string clip)
        {
            lastSpoken = Game.GameTime;
            bool distance = clip.EndsWith("_100") || clip.EndsWith("_300");
            readyAt = lastSpoken + (distance ? 2400 : 2000);
            LastClip = clip;
            audio.Play(clip);
        }

        public void PlayCalculating() => Say("calculating");
        public void PlayReCalculating() => Say("re_calculating");
        public void PlayArrived() => Say("arrived");

        public void Reset()
        {
            turn = pending = 0;
            stage = Stage.None;
            lastCorrection = Game.GameTime - 15000;
            readyAt = Game.GameTime;
            audio.Stop();
        }
    }
}
