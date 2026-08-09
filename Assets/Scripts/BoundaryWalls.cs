using UnityEngine;

namespace JapaneseGarden
{
    /// <summary>
    /// Genera automaticamente quattro muri invisibili lungo il perimetro del
    /// terreno, per impedire al giocatore di uscire dalla mappa.
    ///
    /// Non richiede di inserire coordinate a mano: legge i bounds reali del
    /// riferimento indicato (di norma il terreno) e ci costruisce sopra le
    /// barriere. Se un domani allarghi o sposti il terreno, i muri si adeguano
    /// da soli al prossimo avvio.
    ///
    /// USO: crea un GameObject vuoto in scena chiamato "Boundaries", aggiungi
    /// questo componente e trascina "earth" nel campo Ground Reference.
    /// I muri sono soli Collider senza Renderer, quindi invisibili in gioco.
    /// </summary>
    [DisallowMultipleComponent]
    public class BoundaryWalls : MonoBehaviour
    {
        [Header("Riferimento")]
        [Tooltip("Oggetto da cui ricavare l'area di gioco: di solito il terreno (earth). " +
                 "Se vuoto vengono usati i bounds combinati di tutti i figli.")]
        [SerializeField] private Renderer groundReference;

        [Header("Dimensioni dei muri")]
        [Tooltip("Altezza dei muri in metri. Deve superare qualsiasi punto raggiungibile a piedi")]
        [SerializeField] private float wallHeight = 12f;

        [Tooltip("Spessore dei muri. Un valore troppo sottile puo' essere attraversato ad alta velocita'")]
        [SerializeField] private float wallThickness = 1f;

        [Tooltip("Margine rispetto al bordo del terreno. Positivo = muri piu' interni, " +
                 "negativo = piu' esterni")]
        [SerializeField] private float inset = 0.25f;

        [Tooltip("Quanto i muri scendono sotto il livello piu' basso del terreno, " +
                 "per evitare fessure sui bordi in pendenza")]
        [SerializeField] private float depthBelowGround = 3f;

        [Header("Rete di sicurezza")]
        [Tooltip("Se il giocatore finisce comunque sotto questa quota viene riportato al punto di partenza")]
        [SerializeField] private bool enableFallSafety = true;

        [SerializeField] private float fallThresholdY = -30f;

        [Tooltip("Se vuoto viene cercato l'oggetto con tag 'Player'")]
        [SerializeField] private Transform player;

        private Vector3 _playerSpawn;
        private CharacterController _playerController;
        private Bounds _area;

        private void Awake()
        {
            _area = ComputeArea();
            BuildWalls();
            SetupFallSafety();
        }

        // ---------------------------------------------------------------- costruzione

        private Bounds ComputeArea()
        {
            if (groundReference != null)
            {
                return groundReference.bounds;
            }

            // nessun riferimento esplicito: uniamo i bounds di tutti i Renderer in scena.
            // NB: si usa l'overload senza FindObjectsSortMode, deprecato da Unity 6
            Renderer[] all = FindObjectsByType<Renderer>();

            if (all.Length == 0)
            {
                // scena vuota: ripieghiamo su un'area di default invece di bloccarci
                return new Bounds(Vector3.zero, Vector3.one * 20f);
            }

            Bounds b = all[0].bounds;
            for (int i = 1; i < all.Length; i++)
            {
                b.Encapsulate(all[i].bounds);
            }
            return b;
        }

        private void BuildWalls()
        {
            float minX = _area.min.x + inset;
            float maxX = _area.max.x - inset;
            float minZ = _area.min.z + inset;
            float maxZ = _area.max.z - inset;

            float sizeX = maxX - minX;
            float sizeZ = maxZ - minZ;

            // i muri partono sotto il punto piu' basso del terreno e salgono:
            // cosi' non restano fessure dove il bordo e' in pendenza
            float bottomY = _area.min.y - depthBelowGround;
            float centerY = bottomY + wallHeight * 0.5f;

            float centerX = (minX + maxX) * 0.5f;
            float centerZ = (minZ + maxZ) * 0.5f;

            // lato nord (Z massimo) e sud (Z minimo)
            CreateWall("Wall_North",
                new Vector3(centerX, centerY, maxZ + wallThickness * 0.5f),
                new Vector3(sizeX + wallThickness * 2f, wallHeight, wallThickness));

            CreateWall("Wall_South",
                new Vector3(centerX, centerY, minZ - wallThickness * 0.5f),
                new Vector3(sizeX + wallThickness * 2f, wallHeight, wallThickness));

            // lato est (X massimo) e ovest (X minimo)
            CreateWall("Wall_East",
                new Vector3(maxX + wallThickness * 0.5f, centerY, centerZ),
                new Vector3(wallThickness, wallHeight, sizeZ));

            CreateWall("Wall_West",
                new Vector3(minX - wallThickness * 0.5f, centerY, centerZ),
                new Vector3(wallThickness, wallHeight, sizeZ));
        }

        private void CreateWall(string wallName, Vector3 worldCenter, Vector3 size)
        {
            GameObject go = new GameObject(wallName);
            go.transform.SetParent(transform, false);
            go.transform.position = worldCenter;
            go.transform.rotation = Quaternion.identity;

            BoxCollider box = go.AddComponent<BoxCollider>();
            box.size = size;

            // nessun Renderer: il muro esiste per la fisica ma non si vede
        }

        // ---------------------------------------------------------------- rete di sicurezza

        private void SetupFallSafety()
        {
            if (!enableFallSafety) return;

            if (player == null)
            {
                GameObject tagged = GameObject.FindGameObjectWithTag("Player");
                if (tagged != null) player = tagged.transform;
            }

            if (player == null)
            {
                // nessun giocatore individuato (campo Player vuoto e nessun oggetto
                // con tag "Player"): la rete di sicurezza resta semplicemente inattiva
                enableFallSafety = false;
                return;
            }

            _playerSpawn = player.position;
            _playerController = player.GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (!enableFallSafety || player == null) return;

            if (player.position.y < fallThresholdY)
            {
                RespawnPlayer();
            }
        }

        private void RespawnPlayer()
        {
            // il CharacterController sovrascrive gli spostamenti diretti del Transform:
            // va disattivato per il tempo del teletrasporto, altrimenti la posizione
            // viene ripristinata al frame successivo
            bool hadController = _playerController != null && _playerController.enabled;

            if (hadController) _playerController.enabled = false;

            player.position = _playerSpawn;

            if (hadController) _playerController.enabled = true;
        }

        // ---------------------------------------------------------------- visualizzazione

        /// <summary>
        /// Disegna in Scene view il perimetro che verra' generato, cosi' puoi
        /// verificarlo senza dover entrare in Play Mode.
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            Bounds preview = Application.isPlaying ? _area : PreviewArea();

            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.9f);

            float minX = preview.min.x + inset;
            float maxX = preview.max.x - inset;
            float minZ = preview.min.z + inset;
            float maxZ = preview.max.z - inset;
            float bottomY = preview.min.y - depthBelowGround;
            float topY = bottomY + wallHeight;

            DrawBoxEdges(minX, maxX, minZ, maxZ, bottomY, topY);
        }

        private Bounds PreviewArea()
        {
            if (groundReference != null) return groundReference.bounds;
            return new Bounds(transform.position, Vector3.one * 20f);
        }

        private static void DrawBoxEdges(float minX, float maxX, float minZ, float maxZ,
                                         float bottomY, float topY)
        {
            Vector3 a1 = new Vector3(minX, bottomY, minZ);
            Vector3 b1 = new Vector3(maxX, bottomY, minZ);
            Vector3 c1 = new Vector3(maxX, bottomY, maxZ);
            Vector3 d1 = new Vector3(minX, bottomY, maxZ);

            Vector3 a2 = new Vector3(minX, topY, minZ);
            Vector3 b2 = new Vector3(maxX, topY, minZ);
            Vector3 c2 = new Vector3(maxX, topY, maxZ);
            Vector3 d2 = new Vector3(minX, topY, maxZ);

            Gizmos.DrawLine(a1, b1); Gizmos.DrawLine(b1, c1);
            Gizmos.DrawLine(c1, d1); Gizmos.DrawLine(d1, a1);

            Gizmos.DrawLine(a2, b2); Gizmos.DrawLine(b2, c2);
            Gizmos.DrawLine(c2, d2); Gizmos.DrawLine(d2, a2);

            Gizmos.DrawLine(a1, a2); Gizmos.DrawLine(b1, b2);
            Gizmos.DrawLine(c1, c2); Gizmos.DrawLine(d1, d2);
        }
    }
}
