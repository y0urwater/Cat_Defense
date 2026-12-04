using System;
using UnityEngine;

 
 
 
public class PooledParticle : MonoBehaviour
{
    public event Action<PooledParticle> OnFinished;

    private ParticleSystem _particle;
    private bool _isPlaying;

    private void Awake()
    {
        _particle = GetComponent<ParticleSystem>();
        if (_particle == null)
            return;

        ParticleSystem.MainModule main = _particle.main;
        main.playOnAwake = false;
        _particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

     
    public void Play(Vector3 position)
    {
        transform.position = position;
        _isPlaying = true;

        if (_particle == null)
        {
            _isPlaying = false;
            OnFinished?.Invoke(this);
            return;
        }

        _particle.Clear(true);
        _particle.Play(true);
    }

     
    public void Stop()
    {
        _isPlaying = false;
        if (_particle != null)
            _particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void Update()
    {
        if (!_isPlaying || _particle == null)
            return;

        if (_particle.IsAlive(true))
            return;

        _isPlaying = false;
        OnFinished?.Invoke(this);
    }
}
