using System.Collections;
using UnityEngine;

namespace PI3JC.Scenario
{
    public sealed class ShelfBooksAnimation : MonoBehaviour
    {
        [SerializeField] private Transform floatingBooks;
        [SerializeField] private Vector3 shelfPosition;

        private const string TopBookName = "Книга.003";
        private const float ShelfFrontDepth = -2.6f;
        private const float ShelfTierHeight = 2.47f;
        private const float FloorClearance = 0.002f;

        // Nomes dos livros individuais no FBX plateleira1, em ordem de saída.
        private static readonly string[] NeighborNames =
        {
            "Книга.021", "Книга.020", "Книга.019", "Книга.018"
        };

        private static readonly string[] BooksToMove =
        {
            "Книга.041", "Книга.040", "Книга.039"
        };

        private IEnumerator Start()
        {
            if (floatingBooks == null) yield break;

            Transform shelf = floatingBooks.parent;
            Transform topBook = shelf.Find(TopBookName);
            float floorHeight = FindFloorHeight();
            var neighbors = new Transform[NeighborNames.Length];
            var restPositions = new Vector3[neighbors.Length];
            for (int i = 0; i < neighbors.Length; i++)
            {
                neighbors[i] = shelf.Find(NeighborNames[i]);
                if (neighbors[i] != null)
                    restPositions[i] = neighbors[i].localPosition;
            }

            Vector3 floatingPosition = floatingBooks.localPosition;
            // Passa pela frente do móvel antes de deslizar até o encaixe.
            Vector3 frontOfSlot = new Vector3(shelfPosition.x, shelfPosition.y, ShelfFrontDepth);
            Vector3 frontOfStart = new Vector3(floatingPosition.x, floatingPosition.y, frontOfSlot.z);

            yield return new WaitForSeconds(0.8f);
            yield return FillEmptyShelf(shelf);
            while (true)
            {
                yield return Slide(floatingBooks, floatingPosition, frontOfStart, 0.55f);
                yield return Slide(floatingBooks, frontOfStart, frontOfSlot, 1.4f, 0.45f);
                yield return Slide(floatingBooks, frontOfSlot, shelfPosition, 0.7f);

                if (topBook != null)
                    yield return DropAndReturn(topBook, floorHeight);

                for (int i = 0; i < neighbors.Length; i++)
                {
                    if (neighbors[i] != null)
                        yield return Slide(neighbors[i], restPositions[i], InFront(restPositions[i]), 0.24f);
                }

                yield return new WaitForSeconds(0.35f);
                for (int i = neighbors.Length - 1; i >= 0; i--)
                {
                    if (neighbors[i] != null)
                        yield return Slide(neighbors[i], InFront(restPositions[i]), restPositions[i], 0.24f);
                }

                yield return new WaitForSeconds(4f);
                yield return Slide(floatingBooks, shelfPosition, frontOfSlot, 0.65f);
                yield return Slide(floatingBooks, frontOfSlot, frontOfStart, 1.4f, 0.45f);
                yield return Slide(floatingBooks, frontOfStart, floatingPosition, 0.55f);
                yield return new WaitForSeconds(1.6f);
            }
        }

        private static IEnumerator FillEmptyShelf(Transform shelf)
        {
            foreach (string bookName in BooksToMove)
            {
                Transform book = shelf.Find(bookName);
                if (book == null) continue;

                Vector3 from = book.localPosition;
                // A faixa acima destes três livros está livre, ao lado dos pergaminhos.
                Vector3 to = from + Vector3.up * ShelfTierHeight;
                Vector3 frontOfFrom = new Vector3(from.x, from.y, ShelfFrontDepth);
                Vector3 frontOfTo = frontOfFrom + Vector3.up * ShelfTierHeight;
                yield return Slide(book, from, frontOfFrom, 0.3f);
                yield return Slide(book, frontOfFrom, frontOfTo, 0.48f);
                yield return Slide(book, frontOfTo, to, 0.3f);
            }
        }

        private float FindFloorHeight()
        {
            Transform floor = transform.root.Find("Floor");
            if (floor == null) return 0.12f;

            float height = floor.TryGetComponent<Collider>(out var collider)
                ? collider.bounds.max.y
                : floor.position.y;
            Transform woodenFloor = floor.Find("Chao_Madeira_Novo");
            Renderer surface = woodenFloor != null ? woodenFloor.GetComponentInChildren<Renderer>() : null;
            return surface != null ? Mathf.Max(height, surface.bounds.max.y) : height;
        }

        private static IEnumerator DropAndReturn(Transform book, float floorHeight)
        {
            Vector3 rest = book.localPosition;
            Quaternion restRotation = book.localRotation;
            Vector3 edge = new Vector3(rest.x, rest.y + 0.08f, ShelfFrontDepth);
            Vector3 landingWorld = book.parent.TransformPoint(edge + new Vector3(-0.3f, 0f, -1.8f));
            Renderer renderer = book.GetComponent<Renderer>();
            float bottomOffset = renderer != null ? book.position.y - renderer.bounds.min.y : 0f;
            float contactHeight = floorHeight + FloorClearance;
            landingWorld.y = contactHeight + bottomOffset;
            Vector3 landing = book.parent.InverseTransformPoint(landingWorld);

            yield return Slide(book, rest, edge, 0.52f);

            const float fallDuration = 0.64f;
            for (float elapsed = 0f; elapsed < fallDuration; elapsed += Time.deltaTime)
            {
                float progress = elapsed / fallDuration;
                Vector3 position = Vector3.Lerp(edge, landing, progress);
                position.y = Mathf.Lerp(edge.y, landing.y, progress * progress);
                float spin = Mathf.SmoothStep(0f, 1f, progress / 0.8f);
                book.SetLocalPositionAndRotation(
                    position, Quaternion.AngleAxis(-360f * spin, Vector3.right) * restRotation);
                // O canto mais baixo muda enquanto o livro gira.
                if (renderer != null)
                {
                    float correction = contactHeight - renderer.bounds.min.y;
                    if (correction > 0f)
                        book.position += Vector3.up * correction;
                }
                yield return null;
            }
            book.SetLocalPositionAndRotation(landing, restRotation);

            yield return new WaitForSeconds(0.55f);
            yield return Slide(book, landing, edge, 1.05f, 0.35f);
            yield return Slide(book, edge, rest, 0.52f);
        }

        private static Vector3 InFront(Vector3 restPosition)
        {
            return restPosition + Vector3.back * 1.65f;
        }

        private static IEnumerator Slide(Transform book, Vector3 from, Vector3 to, float duration, float lift = 0f)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                float height = Mathf.Sin(progress * Mathf.PI) * lift;
                book.localPosition = Vector3.LerpUnclamped(from, to, progress) + Vector3.up * height;
                yield return null;
            }

            book.localPosition = to;
        }
    }
}
