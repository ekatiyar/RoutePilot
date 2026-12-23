using System;
using GTA;

namespace NavAi
{
    public class NavigationManager
    {
        private readonly AudioPlayer audio = new AudioPlayer();
        private enum Stage { None, Distance, Near, Final }
        private Stage stage;
        private int turn, pending, since, lastCorrection, readyAt, lastSpoken;
        private float lastDistance, finalDistance, finalSpeed;
        internal bool Basic { set => audio.Basic = value; }
        public bool HasPreviousTurn => turn != 0;
        internal string LastClip { get; private set; }

        public void Update(NavigationInfo info, float speed, float lead = 3.35f)
        {
            LastClip = null;
            if (info == null || !(info.Distance >= 0) || float.IsInfinity(info.Distance)) return;
            int now = Game.GameTime;
            int code = info.Turn;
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
            if (code != 3 && code != 4 && code != 7) return;
            if (code == 7 && now-since < 500) return;
            if (code != turn && (turn == 3 || turn == 4) && info.Cue == null &&
                now-since < (d <= speed * 4 ? 200 : 500)) return;

            if (turn != code || (d > lastDistance + 35 && (stage == Stage.Final || (stage != Stage.None && lastDistance <= 45))))
            {
                turn = code;
                stage = Stage.None;
                finalDistance = 0;
            }
            lastDistance = d;
            if (speed < 1) return;
            string name = code == 3 ? "turn_left" : code == 4 ? "turn_right" : "exit_the_highway";
            if (code == 7)
            {
                if (stage == Stage.None && d >= Math.Max(20, speed * 1.5f) && d <= Math.Min(300, speed * 10) && now >= readyAt) { Say(name); stage = Stage.Final; }
                return;
            }

            float movingLead = lead * (0.6f + 0.4f * Math.Min(1f, speed / 22f));
            float final = Math.Max(9, Math.Min(145, speed * movingLead));
            if (d <= final)
            {
                if (stage != Stage.Final && now >= readyAt)
                {
                    if (stage == Stage.Near && (now - lastSpoken < 4000 || d < speed)) return;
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
            if (now < readyAt || stage != Stage.None || d > speed * 10) return;

            // Leave enough time to hear the direction before the short turn call.
            if (d >= speed * Math.Max(5f, lead + 1.65f) &&
                (info.Cue != null || (d >= 75 && d <= 110)))
            {
                if (info.Cue != null) Say(name + info.Cue, d >= 75 && d <= 120 ? name + "_100" : name);
                else Say(name + "_100");
                stage = Stage.Near;
            }
            else if (!audio.Basic && d >= 165 && d <= 210 && d >= speed * Math.Max(5.6f, lead + 2.25f))
            {
                Say(name + "_200");
                stage = Stage.Distance;
            }
            else if (d >= 240 && d <= 305)
            {
                Say(name + "_300");
                stage = Stage.Distance;
            }
        }

        private void Say(string clip, string fallback = null)
        {
            lastSpoken = Game.GameTime;
            bool distance = clip.EndsWith("_100") || clip.EndsWith("_200") || clip.EndsWith("_300");
            readyAt = lastSpoken + (distance ? 2400 : 2000);
            LastClip = clip;
            audio.Play(clip, fallback);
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
