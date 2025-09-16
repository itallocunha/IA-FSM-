using UnityEngine;

public class guardiao2d_noob : MonoBehaviour
{
    public enum estadozin { patrulha, alerta, persegui, atack, chama_ajuda, recua, morto }
    public estadozin atual = estadozin.patrulha;

    [Header("refs")]
    public Transform alvo;   // player
    public float vida = 100f;

    [Header("movimento")]
    public float velocidade = 3f;

    [Header("faixas")]
    public float raioAlerta = 20f;
    public float raioChase = 10f;
    public float melee = 3f;
    public float rangedMax = 10f;

    [Header("combate")]
    public float danoMelee = 15f;
    public float danoRanged = 8f;
    public float cooldownAtaque = 0.6f;
    float podeAtacarEm = 0f;

    [Header("feedback de dano")]
    public int flashes = 2;
    public float duracaoFlash = 0.07f;
    public Color corFlash = new Color(1f, 0.5f, 0.5f, 1f);

    Player2DController alvoVida;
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
        if (vida <= 0f) atual = estadozin.morto;

        switch (atual)
        {
            case estadozin.patrulha:
                transform.position += Vector3.right * Mathf.Sin(Time.time) * (velocidade * 0.002f);
                if (dist <= raioAlerta) atual = estadozin.alerta;
                break;

            case estadozin.alerta:
                if (dist <= raioChase) atual = estadozin.persegui;
                else if (dist > raioAlerta) atual = estadozin.patrulha;
                break;

            case estadozin.persegui:
                IrAte(alvo.position);

                if (vida <= 20f) { atual = estadozin.recua; break; }
                if (vida <= 40f) { atual = estadozin.chama_ajuda; break; }

                if (dist < melee || (dist >= melee && dist <= rangedMax))
                    atual = estadozin.atack;

                if (dist > raioAlerta) atual = estadozin.patrulha;
                break;

            case estadozin.atack:
                if (Time.time >= podeAtacarEm && alvoVida != null)
                {
                    float d = Vector2.Distance(transform.position, alvo.position);
                    if (d < melee) alvoVida.LevarDano(danoMelee);
                    else if (d <= rangedMax) alvoVida.LevarDano(danoRanged);

                    podeAtacarEm = Time.time + cooldownAtaque;
                }
                atual = estadozin.persegui;
                break;

            case estadozin.chama_ajuda:
                atual = estadozin.persegui;
                break;

            case estadozin.recua:
                Vector3 dir = (transform.position - alvo.position).normalized;
                transform.position += dir * (velocidade * Time.deltaTime);
                vida = Mathf.Min(100f, vida + 6f * Time.deltaTime);
                if (dist < raioChase || vida >= 40f) atual = estadozin.persegui;
                break;

            case estadozin.morto:
                // opcional: animação/efeito e depois destruir
                Destroy(gameObject);
                break;
        }
    }

    void IrAte(Vector3 p)
    {
        Vector3 dir = (p - transform.position).normalized;
        transform.position += dir * (velocidade * Time.deltaTime);
    }

    // ==== RECEBER DANO DO PROJÉTIL ====
    public void ReceberDano(float qtd, Vector2? empurrao = null)
    {
        if (vida <= 0f) return;

        vida -= Mathf.Abs(qtd);

        // alerta/reação imediata
        if (alvo != null)
            atual = estadozin.persegui;

        StopCoroutine(nameof(FlashHit));
        StartCoroutine(nameof(FlashHit));

        // empurrão leve (opcional)
        if (empurrao.HasValue)
            transform.position += (Vector3)(empurrao.Value * 0.02f);

        if (vida <= 0f)
        {
            atual = estadozin.morto;
        }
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
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, raioAlerta);
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.position, raioChase);
        Gizmos.color = Color.green; Gizmos.DrawWireSphere(transform.position, melee);
        Gizmos.color = Color.blue; Gizmos.DrawWireSphere(transform.position, rangedMax);
    }
}
