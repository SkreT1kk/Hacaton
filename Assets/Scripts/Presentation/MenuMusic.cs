using UnityEngine;

namespace Hacaton.Presentation
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class MenuMusic : MonoBehaviour
    {
        public LocalGameController Game;
        private AudioSource music;
        private AudioClip menuClip, gameClip;

        private void Awake()
        {
            music = GetComponent<AudioSource>();
            menuClip = music.clip;
            gameClip = Resources.Load<AudioClip>("GameMusic");
            music.playOnAwake = false;
            music.loop = true;
            music.spatialBlend = 0;
        }

        private void Update()
        {
            if (!Game) return;
            music.mute = Game.Feedback && Game.Feedback.Muted;
            var desired = Game.IsPlaying ? (Game.Session != null && Game.Session.IsFinished ? null : gameClip) : menuClip;
            if (music.clip != desired) { music.Stop(); music.clip = desired; }
            if (music.clip && !music.isPlaying) music.Play();
        }
    }
}
