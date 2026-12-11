using UnityEngine;

namespace TurboCrash
{
    /// <summary>
    /// Todos los parámetros de "Game Feel" de la nave en un único asset editable
    /// (Assets/_Project/Settings/PlayerTuning.asset). Se puede modificar en Play Mode.
    /// </summary>
    [CreateAssetMenu(menuName = "Turbo Crash/Player Tuning", fileName = "PlayerTuning")]
    public class PlayerTuning : ScriptableObject
    {
        [Header("Área de vuelo (relativa al raíl)")]
        [Tooltip("Mitad del ancho del área jugable (m).")] public float boundsHalfWidth = 10f;
        [Tooltip("Mitad del alto del área jugable (m).")] public float boundsHalfHeight = 5.5f;
        [Tooltip("Margen en el que la nave frena suavemente al acercarse al borde (m).")] public float edgeSoftZone = 1.5f;

        [Header("Movimiento lateral / vertical (inercia)")]
        [Tooltip("Velocidad lateral máxima (m/s).")] public float maxStrafeSpeed = 15f;
        [Tooltip("Velocidad vertical máxima (m/s).")] public float maxVerticalSpeed = 11f;
        [Tooltip("Aceleración al pulsar (m/s²). Alta = respuesta inmediata.")] public float acceleration = 85f;
        [Tooltip("Desaceleración al soltar (m/s²). Algo menor que la aceleración = frenado fluido.")] public float deceleration = 55f;
        [Tooltip("Multiplicador de aceleración al invertir el sentido (giro brusco).")] public float turnaroundMultiplier = 1.8f;
        [Tooltip("Curva de sensibilidad del stick/teclado: X = entrada (0-1), Y = salida (0-1).")]
        public AnimationCurve inputResponse = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0.6f), new Keyframe(0.5f, 0.38f, 1.1f, 1.1f), new Keyframe(1f, 1f, 1.6f, 0f));
        [Tooltip("Zona muerta radial del stick.")] [Range(0f, 0.5f)] public float stickDeadZone = 0.15f;

        [Header("Control con ratón")]
        [Tooltip("Ganancia proporcional: cuánto 'tira' el puntero de la nave.")] public float mouseFollowGain = 5.5f;
        [Tooltip("Distancia (m) por debajo de la cual la nave no corrige hacia el puntero.")] public float mouseDeadZone = 0.25f;

        [Header("Suavizado de giros (banking)")]
        [Tooltip("Alabeo máximo (roll) al desplazarse lateralmente (grados).")] public float maxBankAngle = 38f;
        [Tooltip("Cabeceo máximo (pitch) al subir/bajar (grados).")] public float maxPitchAngle = 16f;
        [Tooltip("Guiñada (yaw) máxima hacia la dirección de movimiento (grados).")] public float maxYawAngle = 9f;
        [Tooltip("Tiempo de suavizado de la rotación (s). SmoothDamp.")] public float rotationSmoothTime = 0.12f;

        [Header("Velocidad de avance (raíl)")]
        public float cruiseSpeed = 38f;
        public float boostSpeed = 66f;
        public float brakeSpeed = 20f;
        [Tooltip("Aceleración al ganar velocidad (m/s²).")] public float forwardAcceleration = 55f;
        [Tooltip("Deceleración al perder velocidad (m/s²).")] public float forwardDeceleration = 35f;
        [Tooltip("Energía máxima del turbo.")] public float boostEnergyMax = 100f;
        [Tooltip("Consumo de turbo por segundo.")] public float boostDrainPerSecond = 38f;
        [Tooltip("Recarga de turbo por segundo.")] public float boostRegenPerSecond = 16f;
        [Tooltip("Retardo antes de empezar a recargar (s).")] public float boostRegenDelay = 0.7f;
        [Tooltip("Energía mínima para poder reactivar el turbo tras agotarlo.")] public float boostReactivateThreshold = 20f;

        [Header("Tonel / Esquiva (Barrel Roll)")]
        [Tooltip("Velocidad lateral del dash (m/s).")] public float dashSpeed = 30f;
        [Tooltip("Duración del dash (s).")] public float dashDuration = 0.32f;
        [Tooltip("Enfriamiento tras el dash (s).")] public float dashCooldown = 0.45f;
        [Tooltip("Curva de velocidad del dash a lo largo de su duración (0-1).")]
        public AnimationCurve dashSpeedCurve = new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.6f, 0.85f), new Keyframe(1f, 0.2f));
        [Tooltip("INPUT BUFFER: si se pulsa esquivar durante el cooldown, se recuerda este tiempo (s).")]
        public float dashInputBuffer = 0.18f;
        [Tooltip("GRACIA DE ESQUIVA ('coyote dodge'): ventana tras un impacto en la que esquivar aún lo anula (s).")]
        public float dodgeGraceWindow = 0.09f;

        [Header("Daño y respuesta al impacto")]
        public int maxHealth = 5;
        [Tooltip("Invulnerabilidad tras recibir daño (s).")] public float postHitInvulnerability = 1.25f;
        [Tooltip("Frecuencia de parpadeo durante la invulnerabilidad (Hz).")] public float blinkFrequency = 14f;
        [Tooltip("Duración del hit-stop al recibir daño (s, tiempo real).")] public float hitStopOnDamage = 0.07f;
        [Tooltip("Duración del hit-stop al destruir un enemigo (s).")] public float hitStopOnKill = 0.025f;
        [Tooltip("Empuje lateral al recibir un impacto (m/s).")] public float knockbackSpeed = 9f;
        [Tooltip("Escala de la hitbox respecto al modelo (<1 = hitbox 'perdonadora').")] [Range(0.4f, 1f)] public float hitboxScale = 0.7f;

        [Header("Disparo")]
        [Tooltip("Disparos por segundo.")] public float fireRate = 9f;
        [Tooltip("Multiplicador de cadencia con el power-up.")] public float rapidFireMultiplier = 2.2f;
        public float rapidFireDuration = 8f;
        public float projectileSpeed = 150f;
        public float projectileLifetime = 1.4f;

        [Header("Cámara (feedback)")]
        public float baseFov = 62f;
        public float boostFov = 76f;
        public float brakeFov = 56f;
        [Tooltip("Velocidad de interpolación del FOV.")] public float fovLerpSpeed = 4f;
        [Tooltip("Fuerza del temblor de cámara al recibir daño.")] public float shakeOnHit = 0.9f;
        public float shakeOnKill = 0.25f;
        public float shakeOnDash = 0.12f;
    }
}
