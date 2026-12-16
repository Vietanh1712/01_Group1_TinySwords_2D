using UnityEngine;

/// <summary>
/// Map 4 only. Boss Orc on this map has 18000 HP and a health bar sitting on the sprite's head.
/// Lives on Boss_Orc_Map4 so other maps keep the shared Boss_Orc prefab unchanged.
/// </summary>
[RequireComponent(typeof(Enemy))]
[RequireComponent(typeof(SpriteRenderer))]
public class Map4BossTuning : MonoBehaviour
{
    public const float Map4BossHealth = 18000f;

    private Enemy enemy;
    private SpriteRenderer spriteRenderer;
    private Transform barRoot;

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (enemy == null) enemy = GetComponent<Enemy>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        // BossOrc.Awake writes the shared 10000 HP default. Override before WaveSpawner.Initialize copies baseMaxHealth.
        if (enemy != null)
        {
            enemy.baseMaxHealth = Map4BossHealth;
            enemy.maxHealth = Map4BossHealth;
        }

        PlaceBarAboveHead();
    }

    private void LateUpdate()
    {
        PlaceBarAboveHead();
    }

    private void PlaceBarAboveHead()
    {
        if (barRoot == null)
            barRoot = transform.Find("HealthBar_Root");
        if (barRoot == null || spriteRenderer == null || spriteRenderer.sprite == null)
            return;

        float sx = Mathf.Max(0.01f, Mathf.Abs(transform.localScale.x));
        float sy = Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y));
        barRoot.localScale = new Vector3(1.35f / sx, 1.2f / sy, 1f);

        float barHalfHeight = 0.09f * 0.5f * barRoot.localScale.y;
        float headTop = spriteRenderer.sprite.bounds.max.y;
        barRoot.localPosition = new Vector3(0f, headTop + 0.015f + barHalfHeight, 0f);
    }
}
