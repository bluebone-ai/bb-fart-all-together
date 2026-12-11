using UnityEngine;

namespace FartTogether
{
    public sealed class SoundBank : ScriptableObject
    {
        public AudioClip menuMusic, gameMusic, waterLoop, fartLoop;
        public AudioClip click, pop, close, toggle, coin, coinBurst, purchase, error, reward, whoosh;
        public AudioClip[] stars, farts;
        public AudioClip fartLong, fartSqueak, fartBig;
        public AudioClip countdown, go, boost, gasEmpty, gasRefill, overheatWarn, overheat;
        public AudioClip splash, bump, checkpoint, sink, win, lose;
    }
}
