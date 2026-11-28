using System;
using TMPro;
using Hacaton.Core;
using UnityEngine;

namespace Hacaton.Presentation
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class PaperFeedback : MonoBehaviour
    {
        [Range(0, 1)] public float SoundVolume = 0.32f;
        public bool Muted;
        public TMP_Text Caption;
        public bool IsCaptureVisible { get { return Caption && Caption.gameObject.activeSelf; } }
        private AudioSource source;
        private AudioClip dot, stroke, capture, reject;
        private AudioClip hover;
        private AudioClip errorClip, connectedClip, wallClip, towerClip;
        private AudioSource timerSource;
        public void ButtonHover()
        {
            if (Muted) return;
            if (!hover) hover = Resources.Load<AudioClip>("ButtonHover");
            if (hover && source) { source.pitch = 1f; source.PlayOneShot(hover, SoundVolume); }
        }
        private float captionStart = -10;
        private RectTransform score;
        private Vector3 scoreScale;
        private float scoreStart;
        private Vector2 captionOrigin;

        private void Awake()
        {
            source = GetComponent<AudioSource>(); source.playOnAwake = false; source.spatialBlend = 0;
            errorClip=Resources.Load<AudioClip>("SoundError");connectedClip=Resources.Load<AudioClip>("SoundConnected");wallClip=Resources.Load<AudioClip>("SoundWall");
            towerClip=Resources.Load<AudioClip>("SoundTower");
            timerSource=gameObject.AddComponent<AudioSource>();timerSource.playOnAwake=false;timerSource.spatialBlend=0;timerSource.loop=true;timerSource.clip=Resources.Load<AudioClip>("SoundTimer");
            dot = MakeClip("Nib touch", 0.085f, 410, 0.55f);
            stroke = MakeClip("Pencil stroke", 0.075f, 180, 0.9f);
            capture = MakeClip("Ink capture", 0.38f, 540, 0.18f);
            reject = MakeClip("Soft correction", 0.075f, 170, 0.25f);
            if (Caption) { captionOrigin=Caption.rectTransform.anchoredPosition; Caption.gameObject.SetActive(false); }
        }
        public void Touch(bool isStroke) { Play(isStroke ? stroke : (towerClip ? towerClip : dot), 0.65f); }
        public void Reject() { Play(errorClip ? errorClip : reject, 0.65f); }
        public void Connected() { Play(connectedClip, 0.8f); }
        public void Victory() { Play(Resources.Load<AudioClip>("SoundVictory"), 0.9f); }
        public void TimerTicking(bool active)
        {
            if(!timerSource)return;
            timerSource.volume=Muted?0:SoundVolume;
            if(active && !Muted && timerSource.clip){if(!timerSource.isPlaying)timerSource.Play();}
            else if(timerSource.isPlaying)timerSource.Stop();
        }
        public void Capture(double area, PointColor owner, TMP_Text scoreText, bool bonus = true)
        {
            Play(wallClip ? wallClip : capture, 0.8f);
            if (score) score.localScale = scoreScale;
            score = scoreText.rectTransform; scoreScale = score.localScale; scoreStart = Time.unscaledTime;
            if (Caption)
            {
                Caption.text = (area > 0 ? "+" + area.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("ru-RU")) + " кл.²" : "СТЕНЫ ОБЪЕДИНЕНЫ") + (bonus ? "   ·   ЕЩЁ ОДИН ХОД" : "");
                Caption.color = owner == PointColor.Red ? Palette.Red : Palette.Ink;
                captionStart = Time.unscaledTime; Caption.gameObject.SetActive(true);
            }
        }
        private void Update()
        {
            source.volume = Muted ? 0 : SoundVolume;
            if (score)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - scoreStart) / 0.38f);
                score.localScale = scoreScale * (1 + Mathf.Sin(t * Mathf.PI) * 0.16f);
                if (t >= 1) { score.localScale = scoreScale; score = null; }
            }
            if (IsCaptureVisible)
            {
                float t = Time.unscaledTime - captionStart;
                Caption.rectTransform.anchoredPosition = captionOrigin + Vector2.up * (Mathf.Clamp01(t / 0.35f) * 8);
                Color tint = Caption.color; tint.a = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((1.8f - t) / 0.35f); Caption.color = tint;
                if (t >= 1.8f) Caption.gameObject.SetActive(false);
            }
        }
        public void ResetFeedback()
        {
            TimerTicking(false);
            if (Caption) Caption.gameObject.SetActive(false);
            if (score) { score.localScale = scoreScale; score = null; }
        }
        private void Play(AudioClip clip, float volume)
        {
            if (!Muted && clip) { source.volume = SoundVolume; source.pitch = UnityEngine.Random.Range(0.96f, 1.04f); source.PlayOneShot(clip, volume); }
        }
        private static AudioClip MakeClip(string name, float duration, float frequency, float noiseAmount)
        {
            const int rate = 22050;
            var samples = new float[(int)(rate * duration)];
            var random = new System.Random(name.Length * 1729);
            float filtered = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)rate, t = time / duration;
                filtered = filtered * 0.76f + ((float)random.NextDouble() * 2 - 1) * 0.24f;
                float envelope = Mathf.Min(1, time / 0.005f) * Mathf.Min(1, (duration - time) / 0.005f) * Mathf.Pow(1 - t, 2);
                float tone = Mathf.Sin(2 * Mathf.PI * (frequency * time + frequency * 0.25f * time * t));
                samples[i] = (filtered * noiseAmount + tone * (1 - noiseAmount) * 0.28f) * envelope * 0.5f;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false); clip.SetData(samples, 0); return clip;
        }
        private void OnDestroy()
        {
            if (dot) Destroy(dot); if (stroke) Destroy(stroke); if (capture) Destroy(capture); if (reject) Destroy(reject);
        }
    }
}
