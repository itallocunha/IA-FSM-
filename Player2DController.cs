using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D))]
public class Player2DController : MonoBehaviour
{
    [Header("movimento")]
    public float velocidade = 5f;

    [Header("vida")]
    public float vidaMax = 100f;
    public float vidaAtual;

    [Header("feedback de dano")]
    public int flashes = 3;
    public float duracaoFlash = 0.06f;
    public Color corFlash = new Color(1f, 0.4f, 0.4f, 1f);

    [Header("barra de vida")]
    public Vector3 hpOffset = new Vector3(0f, 0.8f, 0f);
    public float hpLargura = 1.2f;
    public float hpAltura = 0.15f;
    public int hpSortingOrder = 999;

    [Header("tiro (ranged)")]
    public GameObject projectilePrefab;      // opcional (se não atribuir, cria em runtime)
    public float projectileSpeed = 14f;
    public float projectileDamage = 20f;
    public float projectileLifetime = 2.5f;
    public float fireCooldown = 0.15f;
    public Vector2 muzzleOffset = new Vector2(0.35f, 0.15f);

    Rigidbody2D rb;
    bool morrendo = false;
    float podeAtirarEm = 0f;

    // renderers para piscar
    SpriteRenderer[] spriteRenderers;

    // barra de vida
    Transform hpRoot;
    SpriteRenderer hpBG, hpFill;
    Sprite pixelSprite;

    // flip
    Vector3 scaleBase;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        vidaAtual = vidaMax;

        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);

        // sprite 1x1 (para barra e projétil runtime)
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        pixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 100f);

        // barra de vida
        CriarBarraVida();
        AtualizarBarraVida();

        // projétil padrão em runtime (se não houver prefab)
        if (!projectilePrefab)
            projectilePrefab = CriarProjetoBasicoEmRuntime();

        scaleBase = transform.localScale;
    }

    void Update()
    {
        if (morrendo) return;

        // entrada de movimento
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector2 dir = new Vector2(h, v).normalized;

        // movimento (rb.velocity é mais compatível)
        rb.linearVelocity = dir * velocidade;

        // travas extras
        rb.angularVelocity = 0f;
        rb.SetRotation(0f);

        // flip horizontal conforme input
        if (h > 0.01f)
            transform.localScale = new Vector3(Mathf.Abs(scaleBase.x), scaleBase.y, scaleBase.z);
        else if (h < -0.01f)
            transform.localScale = new Vector3(-Mathf.Abs(scaleBase.x), scaleBase.y, scaleBase.z);

        // tiro (botão esquerdo)
        if (Input.GetMouseButton(0) && Time.time >= podeAtirarEm)
        {
            DispararProjetilAteMouse();
            podeAtirarEm = Time.time + fireCooldown;
        }
    }

    void LateUpdate()
    {
        // acompanha o player
        if (hpRoot != null)
            hpRoot.position = transform.position + hpOffset;
    }

    void OnCollisionStay2D(Collision2D _)
    {
        rb.angularVelocity = 0f;
        rb.SetRotation(0f);
    }

    // ===== VIDA / DANO =====
    public void LevarDano(float qtd)
    {
        if (morrendo) return;

        vidaAtual -= Mathf.Abs(qtd);
        vidaAtual = Mathf.Clamp(vidaAtual, 0f, vidaMax);

        AtualizarBarraVida();
        StopCoroutine(nameof(FlashHit));
        StartCoroutine(nameof(FlashHit));

        if (vidaAtual <= 0f)
            StartCoroutine(MorrerERestartar());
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

    System.Collections.IEnumerator MorrerERestartar()
    {
        if (morrendo) yield break;
        morrendo = true;

        // para o movimento e esconde o player
        rb.linearVelocity = Vector2.zero;
        foreach (var sr in spriteRenderers) sr.enabled = false;

        yield return new WaitForSeconds(0.5f);

        // reinicia a cena
        var cena = SceneManager.GetActiveScene();
        SceneManager.LoadScene(cena.buildIndex);
    }

    // ===== BARRA DE VIDA =====
    void CriarBarraVida()
    {
        hpRoot = new GameObject("HPBarRoot").transform;
        hpRoot.SetParent(null); // world-space
        hpRoot.position = transform.position + hpOffset;

        var bg = new GameObject("BG");
        bg.transform.SetParent(hpRoot, false);
        hpBG = bg.AddComponent<SpriteRenderer>();
        hpBG.sprite = pixelSprite;
        hpBG.color = new Color(0f, 0f, 0f, 0.45f);
        hpBG.sortingOrder = hpSortingOrder;
        hpBG.transform.localScale = new Vector3(hpLargura, hpAltura, 1f);

        var fill = new GameObject("Fill");
        fill.transform.SetParent(hpRoot, false);
        hpFill = fill.AddComponent<SpriteRenderer>();
        hpFill.sprite = pixelSprite;
        hpFill.color = new Color(0.2f, 0.85f, 0.2f, 1f);
        hpFill.sortingOrder = hpSortingOrder + 1;
    }

    void AtualizarBarraVida()
    {
        if (!hpFill || !hpBG) return;

        float pct = Mathf.Approximately(vidaMax, 0f) ? 0f : vidaAtual / vidaMax;
        pct = Mathf.Clamp01(pct);

        float w = hpLargura * pct;
        hpFill.transform.localScale = new Vector3(w, hpAltura * 0.75f, 1f);

        float left = -hpLargura * 0.5f;
        hpFill.transform.localPosition = new Vector3(left + (w * 0.5f), 0f, 0f);
    }

    // ===== TIRO =====
    void DispararProjetilAteMouse()
    {
        if (projectilePrefab == null || Camera.main == null) return;

        Vector3 mouse = Input.mousePosition;
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(mouse);
        mouseWorld.z = 0f;

        Vector3 origem = transform.position + (Vector3)muzzleOffset;
        Vector2 dir = (mouseWorld - origem).normalized;

        GameObject go = Instantiate(projectilePrefab, origem, Quaternion.identity);
        var proj = go.GetComponent<Projectile2D>();
        if (proj != null)
        {
            proj.Init(dir, projectileSpeed, projectileDamage, projectileLifetime);
        }
        else
        {
            // fallback básico
            var rbProj = go.GetComponent<Rigidbody2D>();
            if (rbProj) rbProj.linearVelocity = dir * projectileSpeed;
        }
    }

    GameObject CriarProjetoBasicoEmRuntime()
    {
        var go = new GameObject("Projectile2D (runtime)");
        go.layer = gameObject.layer; // opcional

        // aparência
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = pixelSprite;
        sr.sortingOrder = 1200;

        // deixar “bolinha”
        go.transform.localScale = new Vector3(0.18f, 0.18f, 1f);

        // collider trigger
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f;

        // rigidbody 2D
        var rbp = go.AddComponent<Rigidbody2D>();
        rbp.gravityScale = 0f;
        rbp.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // script do projétil
        go.AddComponent<Projectile2D>();

        // marca como prefab “template”
        go.SetActive(false);
        return go;
    }
}
