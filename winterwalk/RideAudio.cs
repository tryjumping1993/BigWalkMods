using System;
using UnityEngine;

namespace WinterWalk
{
    // A quiet loop of filtered grains with no external assets. One clip and one local voice.
    internal sealed class RideAudio
    {
        AudioClip clip;
        AudioSource voice;
        bool failed;
        internal static float Level = 1f;     // live, for tests and tuning
        internal void Stop()
        {
            if (voice != null) { voice.Stop(); UnityEngine.Object.Destroy(voice); voice = null; }
        }
        internal void Update(GameObject player, float speed, float cut)
        {
            if (failed) return;
            try
            {
                if (voice == null && speed < 2f) return;
                if (clip == null)
                {
                    var samples = new float[44100];
                    var rng = new System.Random(1283);
                    float slow = 0, fast = 0;
                    for (int i=0; i<samples.Length; ++i)
                    {
                        float n = (float)rng.NextDouble()*2-1;
                        slow += .09f*(n-slow);
                        fast += .65f*(n-fast);
                        samples[i]=(fast-slow)*Mathf.Clamp01(Math.Min(i,samples.Length-1-i)/180f);
                    }
                    clip = AudioClip.Create("Snow edge",samples.Length,1,22050,false);
                    if (clip == null || !clip.SetData(samples,0)) throw new Exception("cannot create snow sound");
                }
                if (voice == null)
                {
                    voice = player.AddComponent<AudioSource>();
                    voice.clip=clip; voice.playOnAwake=false; voice.loop=true; voice.volume=0;
                    voice.Play();
                }
                voice.pitch=.68f+.46f*Mathf.Clamp01(speed/26)+.18f*cut;
                // (at the game's Master x Sound Effects: a bare source follows no slider; FireSound reads the product)
                voice.volume=Mathf.Lerp(voice.volume, (.018f+.095f*cut)*Mathf.Clamp01(speed/14)*FireSound.SliderLevel*Level, .22f);
            }
            catch (Exception e) { failed=true; WalkRuntime.Warn("ride audio",e); Stop(); }
        }
    }
}
