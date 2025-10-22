using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerLaneController : MonoBehaviour
{
    public float moveSpeed = 10f;
    public int currentLaneIndex = 1;
    private Tile currentTile;
    private bool isMoving = false;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow)) TryChangeLane(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow)) TryChangeLane(1);
    }

    void TryChangeLane(int direction)
    {
        if (currentTile == null || isMoving) return;

        int targetIndex = currentLaneIndex + direction;
        if (targetIndex >= 0 && targetIndex < currentTile.laneXPositions.Count)
        {
            currentLaneIndex = targetIndex;
            float targetX = currentTile.laneXPositions[currentLaneIndex];
            StartCoroutine(SmoothMoveToX(targetX));
        }
    }

    IEnumerator SmoothMoveToX(float targetX)
    {
        isMoving = true;
        float time = 0;
        float duration = 0.2f;
        Vector3 start = transform.position;
        Vector3 end = new Vector3(targetX, start.y, start.z);

        while (time < duration)
        {
            time += Time.deltaTime;
            transform.position = Vector3.Lerp(start, end, time / duration);
            yield return null;
        }

        transform.position = end;
        isMoving = false;
    }

    void OnTriggerEnter(Collider other)
    {
        Tile tile = other.GetComponent<Tile>();
        if (tile != null)
        {
            currentTile = tile;
            // Clamp lane index if needed
            currentLaneIndex = Mathf.Clamp(currentLaneIndex, 0, currentTile.laneXPositions.Count - 1);
        }
    }
}
