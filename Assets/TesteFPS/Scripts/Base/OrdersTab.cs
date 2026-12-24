using UnityEngine;

namespace TesteFPS
{
    // Ordens: a lista de objetivos, com o prêmio de cada um. Só leitura; o pagamento sai sozinho no fim do contrato.
    public class OrdersTab : BaseTab
    {
        protected override void DrawContent()
        {
            screen.Ship.LookAt(ShipInterior.View.Ordens);
            MenuKit kit = screen.Kit;
            int done = 0;
            for (int i = 0; i < Orders.All.Length; i++)
            {
                Orders.Order order = Orders.All[i];
                bool finished = Orders.IsDone(order);
                if (finished) done++;
                RectTransform row = screen.Panel(order.title, new Vector2(-650f + i % 2 * 565f, 300f - i / 2 * 104f), new Vector2(553f, 94f));
                HudUI.NewImage("Marca", row, null, finished ? kit.Style.Accent : kit.Style.Track, new Vector2(8f, 94f), new Vector2(-272f, 0f));
                kit.NewText(row, order.title, new Vector2(-252f, 18f), 22, TextAnchor.MiddleLeft, true).color = finished ? kit.Style.Label : kit.Style.Neutral;
                string state = finished ? "CUMPRIDA" : order.progress != null ? order.progress(SaveSystem.Current) : "";
                kit.NewText(row, Orders.PrizeText(order), new Vector2(-252f, -18f), 20, TextAnchor.MiddleLeft).color = finished ? kit.Style.Label : kit.Style.Accent;
                kit.NewText(row, state, new Vector2(260f, -18f), 20, TextAnchor.MiddleRight).color = kit.Style.Label;
            }
            RectTransform head = screen.Panel("Título", new Vector2(-367f, 384f), new Vector2(1118f, 50f));
            kit.NewText(head, "ORDENS CUMPRIDAS: " + done + " DE " + Orders.All.Length, new Vector2(-535f, 0f), 24, TextAnchor.MiddleLeft, true);
            kit.NewText(head, "Cada uma paga uma vez, no fim do contrato.", new Vector2(543f, 0f), 20, TextAnchor.MiddleRight).color = kit.Style.Label;
        }
    }
}
