using UnityEngine;

public class chefao2d_noob : MonoBehaviour
{
    public enum est_chefe
    {
        paradin,
        corre,
        bate,
        especial,
        fugir_curar,
        foi_de_base
    }

    public est_chefe atual = est_chefe.paradin;

    [Header("refs")]
    public Transform alvo;   // player
    Player2DController alvoVida;

    [Header("stats")]
    public float vida = 100f;
    public float velocidade = 2.8f;

    [Header("alcances")]
    public float raioChase = 15f;
    public float melee = 3f;
    public float rangedMax = 10f;

    [Header("combate")]
    public float danoMelee = 18f;
    public float danoRanged = 10f;
    public float danoEspecial = 28f;
    public float cooldownAtaque = 0.7f;
    float podeAtacarEm = 0f;

    [Header("especial")]
    public float cd_especial = 6f;
    float timer_cd = 0f;

    [Header("feedback de dano")]
    public int flashes = 3;
    public float duracaoFlash = 0.07f;
    public Color corFlash = new Color(1f, 0.5f, 0.5f, 1f);

    SpriteRenderer[] spriteRenderers;

    void Awake()
    {
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
    }

    void Start()
    {
        if (alvo != null) alvoVida = alvo.GetComponent<Player2DController>();
    }

    void Update()
    {
        if (!alvo) return;
        if (!alvoVida) alvoVida = alvo.GetComponent<Player2DController>();

        float dist = Vector2.Distance(transform.position, alvo.position);
        if (timer_cd > 0f) timer_cd -= Time.deltaTime;
        if (vida <= 0f) atual = est_chefe.foi_de_base;

        switch (atual)
        {
            case est_chefe.paradin:
                if (dist < raioChase) atual = est_chefe.corre;
                break;

            case est_chefe.corre:
                IrAte(alvo.position);

                if (vida <= 20f) { atual = est_chefe.fugir_curar; break; }
                if (vida <= 50f && timer_cd <= 0f) { atual = est_chefe.especial; break; }

                if (dist < melee || (dist >= melee && dist <= rangedMax))
                    atual = est_chefe.bate;
                break;

            case est_chefe.bate:
                // aplica dano com cooldown igual ao guardião
                if (Time.time >= podeAtacarEm && alvoVida != null)
                {
                    float d = Vector2.Distance(transform.position, alvo.position);
                    if (d < melee) alvoVida.LevarDano(danoMelee);
                    else if (d <= rangedMax) alvoVida.LevarDano(danoRanged);

                    podeAtacarEm = Time.time + cooldownAtaque;
                }
                atual = est_chefe.corre;
                break;

            case est_chefe.especial:
                // ataque especial simples: se o player estiver no alcance "rangedMax", leva dano alto
                if (alvoVida != null)
                {
                    if (Vector2.Distance(transform.position, alvo.position) <= rangedMax)
                        alvoVida.LevarDano(danoEspecial);
                }
                timer_cd = cd_especial;
                atual = est_chefe.corre;
                break;

            case est_chefe.fugir_curar:
                Vector3 dir = (transform.position - alvo.position).normalized;
                transform.position += dir * (velocidade * Time.deltaTime);
                vida = Mathf.Min(100f, vida + 8f * Time.deltaTime);
                if (dist < 4f || vida >= 50f) atual = est_chefe.corre;
                break;

            case est_chefe.foi_de_base:
                // morte do chefão
                Destroy(gameObject);
                break;
        }
    }

    void IrAte(Vector3 p)
    {
        Vector3 dir = (p - transform.position).normalized;
        transform.position += dir * (velocidade * Time.deltaTime);
    }

    // === RECEBER DANO (projétil do player etc.) ===
    public void ReceberDano(float qtd, Vector2? empurrao = null)
    {
        if (vida <= 0f) return;

        vida -= Mathf.Abs(qtd);

        // reação imediata: entra em "corre" atrás do player
        if (alvo != null && atual != est_chefe.foi_de_base)
            atual = est_chefe.corre;

        StopCoroutine(nameof(FlashHit));
        StartCoroutine(nameof(FlashHit));

        // knockback leve (opcional)
        if (empurrao.HasValue)
            transform.position += (Vector3)(empurrao.Value * 0.02f);

        if (vida <= 0f)
            atual = est_chefe.foi_de_base;
    }

    System.Collections.IEnumerator FlashHit()
    {
        var orig = new Color[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++)
            orig[i] = spriteRenderers[i].color;

        for (int i = 0; i < flashes; i++)
        {
            for (int r = 0; r < spriteRenderers.Length; r++)
                spriteRenderers[r].color = corFlash;
            yield return new WaitForSeconds(duracaoFlash);

            for (int r = 0; r < spriteRenderers.Length; r++)
                spriteRenderers[r].color = orig[r];
            yield return new WaitForSeconds(duracaoFlash);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.position, raioChase);
        Gizmos.color = Color.green; Gizmos.DrawWireSphere(transform.position, melee);
        Gizmos.color = Color.blue; Gizmos.DrawWireSphere(transform.position, rangedMax);
    }
}
