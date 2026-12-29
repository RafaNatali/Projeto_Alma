using UnityEngine;

namespace TesteFPS
{
    // Modo Incursão: ouve os acampamentos, dá o prêmio e abre o portal. O objeto só é ligado nesse modo.
    public class CampDirector : MonoBehaviour
    {
        public static CampDirector Instance { get; private set; }

        [SerializeField] private Camp[] camps;
        [Tooltip("O portal abre aqui, ou no lugar livre mais perto. Fica no meio do caminho entre os acampamentos.")]
        [SerializeField] private Transform portalPlace;

        public Camp[] Camps => camps;
        public float PortalPay { get; private set; } // soma dos acampamentos limpos
        public bool PortalOpen { get; private set; }

        private RunController run;
        private bool wantsPortal;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            run = RunController.Instance;
            foreach (Camp camp in camps)
            {
                camp.OnStarted += Camp_Started;
                camp.OnCleared += Camp_Cleared;
                camp.OnAbandoned += Camp_Abandoned;
            }
        }

        private void Update()
        {
            // Sem lugar livre para o portal agora, tenta de novo no próximo quadro.
            if (!wantsPortal || run.Current != RunController.State.EmCombate || !ArenaDirector.Instance.OpenPortal(PortalPay, portalPlace.position)) return;
            wantsPortal = false;
            if (!PortalOpen) HordeSounds.Instance.extraction.Play();
            PortalOpen = true;
        }

        private void Camp_Started(Camp camp)
        {
            run.Waves.Paused = true; // lá dentro só contam as ondas do acampamento
            run.Notify(camp.Title + ": ELIMINE AS " + camp.WaveCount + " ONDAS", true);
        }

        private void Camp_Cleared(Camp camp)
        {
            run.Waves.Paused = false;
            PortalPay = Mathf.Min(1f, PortalPay + camp.Pay);
            wantsPortal = true;
            run.DropCrate(camp.transform.position, false); // carta incomum ou melhor
            run.Notify(camp.Title + " LIMPO: +" + Mathf.RoundToInt(camp.Pay * 100f) + "% NO PORTAL");
        }

        private void Camp_Abandoned(Camp camp)
        {
            run.Waves.Paused = false;
            run.Notify(camp.Title + " ABANDONADO", true);
        }
    }
}
