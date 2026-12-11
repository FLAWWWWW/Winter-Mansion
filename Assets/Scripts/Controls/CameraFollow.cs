using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.25f;     // больше = плавнее и ленивее
    [SerializeField] private float lookAhead = 1.5f;       // заглядывание вперёд по движению
    [SerializeField] private float lookAheadSmooth = 0.4f;

    private Vector3 offset;
    private Vector3 velocity;
    private Vector3 lastTargetPos;
    private Vector3 currentLookAhead;
    private Vector3 lookAheadVelocity;

    private void Start()
    {
        // Запоминаем текущее расстояние от камеры до игрока.
        // Поворот камеры не трогаем, он остаётся таким, как ты выставила.
        offset = transform.position - target.position;
        lastTargetPos = target.position;
    }

    [Tooltip("Сколько секунд без движения, прежде чем камера перестанет «заглядывать вперёд».")]
    [SerializeField] private float lookAheadHoldTime = 0.15f;

    private Vector3 desiredLook;
    private float idleTime;

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 move = target.position - lastTargetPos;
        move.y = 0f;
        lastTargetPos = target.position;

        // Не сбрасываем направление в ноль на кадрах, где цель случайно не сдвинулась
        // (физика обновляется реже, чем рисуются кадры) — иначе камера дёргается.
        if (move.sqrMagnitude > 0.000001f)
        {
            desiredLook = move.normalized * lookAhead;
            idleTime = 0f;
        }
        else
        {
            idleTime += Time.deltaTime;
            if (idleTime >= lookAheadHoldTime)
                desiredLook = Vector3.zero;
        }

        currentLookAhead = Vector3.SmoothDamp(currentLookAhead, desiredLook, ref lookAheadVelocity, lookAheadSmooth);

        Vector3 desiredPos = target.position + offset + currentLookAhead;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, smoothTime);
    }
}