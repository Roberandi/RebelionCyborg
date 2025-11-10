using UnityEngine;

public class SeguirJugador : MonoBehaviour
{
    // =======================================================================
    // ?? VARIABLES PÚBLICAS (Configurar en el Inspector de Unity)
    // =======================================================================

    [Header("Objetivo")]
    [Tooltip("Arrastra aquí el GameObject del Jugador (Player)")]
    public Transform target;

    [Header("Parámetros de Seguimiento")]
    [Tooltip("Define qué tan rápido la cámara se mueve hacia el objetivo. 0.1 es suave.")]
    [Range(0.01f, 1f)]
    public float smoothSpeed = 0.125f;

    [Tooltip("Permite ajustar una posición fija de la cámara (ej. para un desplazamiento lateral 2D).")]
    public Vector3 offset;

    // =======================================================================
    // ?? LATE UPDATE (Para un movimiento de cámara suave)
    // =======================================================================

    // Usamos LateUpdate para asegurar que el jugador se mueva primero,
    // y luego la cámara lo sigue, lo que elimina el 'jitter' o temblor.
    void LateUpdate()
    {
        if (target == null)
        {
            Debug.LogError("¡ERROR! El objetivo (target) no está asignado en el script SeguirJugador.");
            return;
        }

        // 1. Definir la posición deseada de la cámara
        Vector3 desiredPosition = target.position + offset;

        // 2. Interpolar suavemente (Lerp) de la posición actual a la posición deseada
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);

        // 3. Aplicar la nueva posición a la cámara
        transform.position = smoothedPosition;

        // Opcional: Si solo quieres que siga en X e Y, puedes usar:
        // transform.position = new Vector3(smoothedPosition.x, smoothedPosition.y, transform.position.z);
    }
}