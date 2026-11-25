using UnityEngine;

namespace BaldisBasics
{
    internal class AudioPlayer
    {
        private static List<AudioSource> sfx = new();

        public static void SpawnAudio(List<AudioClip> newSfx)
        {
            sfx.Clear();

            GameObject audioFolder = new("Audio");

            foreach (AudioClip clip in newSfx)
            {
                GameObject sfxContainer = new(clip.name);
                sfxContainer.transform.parent = audioFolder.transform;

                AudioSource newAudio = sfxContainer.AddComponent<AudioSource>();
                newAudio.clip = clip;
                newAudio.volume = 1;
                newAudio.playOnAwake = false;
                newAudio.loop = clip.name.Contains("loop");

                sfx.Add(newAudio);
            }
        }

        public static void SetVolume(float newVolume)
        {
            foreach (AudioSource audio in sfx)
            {
                audio.volume = newVolume;
            }
        }

        public static AudioSource? Play(string soundName)
        {
            foreach (AudioSource sfx in sfx)
            {
                if (sfx.gameObject.name == soundName)
                {
                    sfx.rolloffMode = AudioRolloffMode.Linear;
                    sfx.minDistance = 1000;
                    sfx.maxDistance = 1100;
                    sfx.transform.position = Vector3.zero;
                    sfx.Play();

                    return sfx;
                }
            }

            return null;
        }

        public static AudioSource? Play(string soundName, Vector3 position)
        {
            foreach (AudioSource sfx in sfx)
            {
                if (sfx.gameObject.name == soundName)
                {
                    sfx.rolloffMode = AudioRolloffMode.Logarithmic;
                    sfx.minDistance = 1;
                    sfx.maxDistance = 500;
                    sfx.transform.position = position;
                    sfx.Play();

                    return sfx;
                }
            }

            return null;
        }

        public static void Stop(string soundName)
        {
            foreach (AudioSource sfx in sfx)
            {
                if (sfx.name == soundName) sfx.Stop();
            }
        }

        public static void StopAll()
        {
            foreach (AudioSource sfx in sfx)
            {
                sfx.Stop();
            }
        }
    }
}
