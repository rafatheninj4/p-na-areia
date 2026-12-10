using System;
using PeNaAreia.Core;
using UnityEngine;

namespace PeNaAreia.Gameplay
{
    /// <summary>
    /// A bola em cena. Roda a BallSim em passos fixos dentro do FixedUpdate
    /// e avisa quando ela toca a areia, bate na rede ou passa para o outro lado.
    /// </summary>
    public class BallBody : MonoBehaviour
    {
        public BallParams parameters = BallParams.Default;

        [Tooltip("Malha visual que gira com o spin (opcional)")]
        public Transform visual;

        [Tooltip("Marca na areia mostrando onde a bola vai cair (opcional)")]
        public Transform landingMarker;

        public BallParams Parameters => parameters;
        public BallState State => state;
        public bool IsHeld { get; private set; }

        /// <summary>Se existe previsão de onde a bola vai cair (bola em jogo).</summary>
        public bool HasPrediction => IsLive && hasPrediction;
        public Vector3 PredictedLanding => predictedLanding;

        /// <summary>Verdadeiro enquanto a jogada vale. Fica falso quando a bola toca a areia.</summary>
        public bool IsLive { get; private set; }

        public event Action<BallEvent, Vector3> BallEventRaised;
        public event Action<int, TouchKind, float> Touched;

        BallState state;
        bool hasPrediction;
        Vector3 predictedLanding;

        void Awake()
        {
            state = new BallState(transform.position, Vector3.zero, Vector3.zero);
        }

        void FixedUpdate()
        {
            if (IsHeld)
            {
                transform.position = state.position;
                UpdateMarker();
                return;
            }

            int substeps = Mathf.Max(1, Mathf.RoundToInt(Time.fixedDeltaTime / BallSim.FixedStep));
            BallEvent events = BallEvent.None;
            for (int i = 0; i < substeps; i++)
                events |= BallSim.Step(ref state, BallSim.FixedStep, parameters);

            transform.position = state.position;
            if (visual && state.spin.sqrMagnitude > 1e-4f)
                visual.Rotate(state.spin * (Mathf.Rad2Deg * Time.fixedDeltaTime), Space.World);

            if ((events & BallEvent.HitNet) != 0) RefreshPrediction();

            if (IsLive && events != BallEvent.None)
            {
                if ((events & BallEvent.HitGround) != 0) IsLive = false;
                BallEventRaised?.Invoke(events, state.position);
            }

            UpdateMarker();
        }

        /// <summary>Um atleta tocou na bola.</summary>
        public void ApplyTouch(int playerId, TouchKind type, float quality, Vector3 velocity, Vector3 spin)
        {
            IsHeld = false;
            IsLive = true;
            state.velocity = velocity;
            state.spin = spin;
            RefreshPrediction();
            Touched?.Invoke(playerId, type, quality);
        }

        /// <summary>Coloca a bola em jogo a partir de um ponto (lançador do treino).</summary>
        public void Launch(Vector3 position, Vector3 velocity, Vector3 spin)
        {
            IsHeld = false;
            IsLive = true;
            state = new BallState(position, velocity, spin);
            transform.position = position;
            RefreshPrediction();
        }

        /// <summary>Prende a bola num ponto (atleta segurando para sacar).</summary>
        public void Hold(Vector3 position)
        {
            IsHeld = true;
            IsLive = false;
            hasPrediction = false;
            state = new BallState(position, Vector3.zero, Vector3.zero);
            transform.position = position;
        }

        public void Release(Vector3 position)
        {
            IsHeld = false;
            state.position = position;
            transform.position = position;
        }

        /// <summary>Encerra a jogada sem parar a bola (ela continua quicando, mas não gera eventos).</summary>
        public void Kill()
        {
            IsLive = false;
        }

        void RefreshPrediction()
        {
            hasPrediction = BallSim.PredictLanding(state, parameters, out predictedLanding);
        }

        void UpdateMarker()
        {
            if (!landingMarker) return;
            bool show = IsLive && hasPrediction;
            if (landingMarker.gameObject.activeSelf != show) landingMarker.gameObject.SetActive(show);
            if (show) landingMarker.position = new Vector3(predictedLanding.x, 0.02f, predictedLanding.z);
        }
    }
}
