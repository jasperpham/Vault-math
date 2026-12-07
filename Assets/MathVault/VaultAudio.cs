using System;
using UnityEngine;

namespace MathVault
{
    internal sealed class VaultAudio : IDisposable
    {
        internal const float DoorDuration = 2.4f;
        const int SampleRate = 24000;
        readonly AudioSource keypad, door, roomTone;
        readonly AudioClip click, correct, incorrect, motion, reward, ambience, alarm;

        internal VaultAudio(Transform room, Transform podium, Transform hinge)
        {
            keypad = Source(podium,"Keypad audio",new Vector3(0,.88f,0),.65f,4f);
            door = Source(room,"Vault door audio",new Vector3(0,hinge.localPosition.y,hinge.localPosition.z),1.7f,7f);
            roomTone = Source(room,"Vault ventilation audio",new Vector3(0,2.6f,1f),2f,7f);

            click = Clip("Key press",.055f,t =>
                (Noise(t) * .55f + Tone(430,t) * .45f) * Mathf.Exp(-78 * t));
            correct = Clip("Correct answer",.23f,t =>
                Bell(t,660,.14f) * .55f + Bell(t - .07f,880,.16f) * .55f);
            incorrect = Clip("Try again",.27f,t =>
                Bell(t,270,.15f) * .55f + Bell(t - .09f,195,.18f) * .6f);
            motion = Clip("Vault unlocking and opening",DoorDuration,t =>
            {
                float latch = (Tone(105,t) * .5f + Noise(t) * .5f) * Mathf.Exp(-20 * t);
                float travel = Mathf.Sin(Mathf.PI * t / DoorDuration);
                float grind = Tone(48,t) + .35f * Tone(96,t) + .17f * Noise(t);
                float stop = t - 2.19f;
                float thud = stop < 0 ? 0 : Tone(72,stop) * Mathf.Exp(-24 * stop);
                return .52f * latch + .24f * travel * grind + .30f * thud;
            });
            reward = Clip("Treasure reveal",.88f,t =>
                .42f * Bell(t,523.25f,.37f) + .41f * Bell(t - .115f,659.25f,.40f) +
                .39f * Bell(t - .23f,783.99f,.50f) + .32f * Bell(t - .36f,1046.5f,.52f));
            ambience = Clip("Vault ventilation",4f,t =>
                (.62f * Tone(43,t) + .22f * Tone(86,t) + .12f * Tone(129,t)) *
                (.88f + .12f * Tone(.25f,t)), fade: false);
            roomTone.clip = ambience;
            roomTone.loop = true;
            roomTone.volume = .035f;
            roomTone.Play();
            alarm = Clip("Security alert",1.4f,t =>
                .7f * Bell(t,540,.34f) + .63f * Bell(t - .4f,390,.36f) +
                .65f * Bell(t - .8f,540,.46f));
        }

        internal void KeyPress() => keypad.PlayOneShot(click,.40f);
        internal void CorrectAnswer() => keypad.PlayOneShot(correct,.36f);
        internal void IncorrectAnswer() => keypad.PlayOneShot(incorrect,.39f);
        internal void OpenDoor() => door.PlayOneShot(motion,.68f);
        internal void RevealTreasure() => door.PlayOneShot(reward,.59f);
        internal void SecurityAlarm() => door.PlayOneShot(alarm,.64f);

        static AudioSource Source(Transform parent, string name, Vector3 position,
            float minDistance, float maxDistance)
        {
            var source = VaultRoom.Child(parent,name,position).gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0;
            return source;
        }

        static AudioClip Clip(string name, float seconds, Func<float,float> sample, bool fade = true)
        {
            int length = Mathf.RoundToInt(seconds * SampleRate);
            var samples = new float[length];
            const int fadeSamples = SampleRate / 200;
            for (int i = 0; i < length; i++)
            {
                float envelope = fade ? Mathf.Clamp01(Mathf.Min(i,length - 1 - i) / (float)fadeSamples) : 1;
                samples[i] = envelope * sample(i / (float)SampleRate);
            }
            var clip = AudioClip.Create(name,length,1,SampleRate,false);
            clip.SetData(samples,0);
            return clip;
        }

        static float Tone(float hz, float t) => Mathf.Sin(2 * Mathf.PI * hz * t);

        static float Bell(float t, float hz, float length)
        {
            if (t < 0 || t >= length) return 0;
            float envelope = Mathf.Clamp01(t / .005f) * Mathf.Pow(1 - t / length,2);
            return envelope * (Tone(hz,t) + .18f * Tone(hz * 2,t));
        }

        // Keep audio deterministic without changing the puzzle's random sequence.
        static float Noise(float t)
        {
            uint hash = unchecked((uint)Mathf.RoundToInt(t * SampleRate) * 0x9E3779B9u);
            return ((hash ^ (hash >> 11)) & 0xFFFF) / 32767.5f - 1;
        }

        public void Dispose()
        {
            if (roomTone) roomTone.Stop();
            UnityEngine.Object.Destroy(click);
            UnityEngine.Object.Destroy(correct);
            UnityEngine.Object.Destroy(incorrect);
            UnityEngine.Object.Destroy(motion);
            UnityEngine.Object.Destroy(reward);
            UnityEngine.Object.Destroy(ambience);
            UnityEngine.Object.Destroy(alarm);
        }
    }
}
