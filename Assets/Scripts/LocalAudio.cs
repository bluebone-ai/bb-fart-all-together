using UnityEngine;

namespace FartTogether
{
    public sealed class LocalAudio : MonoBehaviour
    {
        private static LocalAudio instance;
        private AudioSource music, effects, engine;
        private SoundBank bank;

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat("MusicVolume", .45f);
            set
            {
                PlayerPrefs.SetFloat("MusicVolume", value);
                if (instance)
                    instance.music.volume = value;
            }
        }

        public static float SoundVolume
        {
            get => PlayerPrefs.GetFloat("SoundVolume", .65f);
            set
            {
                PlayerPrefs.SetFloat("SoundVolume", value);
                if (!instance)
                    return;
                instance.effects.volume = value;
                instance.engine.volume = value * .45f;
            }
        }

        private static LocalAudio Get()
        {
            if (instance)
                return instance;
            var root = new GameObject("Game Audio");
            DontDestroyOnLoad(root);
            instance = root.AddComponent<LocalAudio>();
            instance.bank = Resources.Load<SoundBank>("SoundBank");
            instance.music = root.AddComponent<AudioSource>();
            instance.effects = root.AddComponent<AudioSource>();
            instance.engine = root.AddComponent<AudioSource>();
            instance.music.loop = true;
            instance.engine.loop = true;
            instance.music.volume = MusicVolume;
            instance.effects.volume = SoundVolume;
            instance.engine.volume = SoundVolume * .45f;
            if (instance.bank)
                instance.engine.clip = instance.bank.fartLoop;
            return instance;
        }

        public static void Music(bool race)
        {
            LocalAudio audio = Get();
            if (!audio.bank)
                return;
            audio.music.clip = race ? audio.bank.gameMusic : audio.bank.menuMusic;
            audio.music.Play();
        }

        public static void Toot(bool on)
        {
            LocalAudio audio = Get();
            if (on && !audio.engine.isPlaying && audio.engine.clip)
                audio.engine.Play();
            else if (!on && audio.engine.isPlaying)
                audio.engine.Stop();
        }

        public static void Play(string name)
        {
            LocalAudio audio = Get();
            if (!audio.bank)
                return;

            AudioClip clip = name switch
            {
                "click" => audio.bank.click,
                "countdown" => audio.bank.countdown,
                "go" => audio.bank.go,
                "boost" => audio.bank.boost,
                "bump" => audio.bank.bump,
                "coin" => audio.bank.coin,
                "gasRefill" => audio.bank.gasRefill,
                "overheat" => audio.bank.overheat,
                "checkpoint" => audio.bank.checkpoint,
                "splash" => audio.bank.splash,
                "win" => audio.bank.win,
                "lose" => audio.bank.lose,
                "pop" => audio.bank.pop,
                "close" => audio.bank.close,
                "toggle" => audio.bank.toggle,
                "reward" => audio.bank.reward,
                "coinBurst" => audio.bank.coinBurst,
                "whoosh" => audio.bank.whoosh,
                "error" => audio.bank.error,
                "star" => audio.bank.stars != null && audio.bank.stars.Length > 0
                    ? audio.bank.stars[Random.Range(0, audio.bank.stars.Length)] : null,
                _ => null
            };

            if (clip)
                audio.effects.PlayOneShot(clip);
        }
    }
}
