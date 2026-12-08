import os
script_dir = os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(script_dir, 'CheatNullStyle.cs'), 'r', encoding='utf-8') as f:
    content = f.read()

# Replace the entire UpdateNull function with better navigation
old = '''        // Видит ли Null игрока: стены и объекты блокируют обзор.
        private static bool CanSeePlayer()
        {
            try
            {
                if (nullObject == null || player == null)
                {
                    return false;
                }
                Vector3 from = nullObject.transform.position + Vector3.up * 3f;
                Vector3 to = player.transform.position;
                RaycastHit hit;
                if (Physics.Linecast(from, to, out hit))
                {
                    return hit.transform != null &&
                        (hit.transform == player.transform || hit.transform.IsChildOf(player.transform));
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void UpdateNull(float dt)
        {
            if (nullObject == null || player == null)
            {
                return;
            }'''

new = '''        // Видит ли Null игрока: стены и объекты блокируют обзор.
        private static bool CanSeePlayer()
        {
            try
            {
                if (nullObject == null || player == null)
                {
                    return false;
                }
                Vector3 from = nullObject.transform.position + Vector3.up * 3f;
                Vector3 to = player.transform.position;
                RaycastHit hit;
                if (Physics.Linecast(from, to, out hit))
                {
                    return hit.transform != null &&
                        (hit.transform == player.transform || hit.transform.IsChildOf(player.transform));
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Проверяет, есть ли дверь на пути от Null к цели.
        // Возвращает true, если впереди дверь, к которой можно получить доступ.
        private static bool IsDoorInPath(Vector3 from, Vector3 to, out Vector3 doorPosition)
        {
            doorPosition = Vector3.zero;
            try
            {
                // Проверяем несколько точек на пути
                float distance = Vector3.Distance(from, to);
                int steps = Mathf.Max(1, Mathf.FloorToInt(distance / 3f));
                for (int i = 1; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    Vector3 point = Vector3.Lerp(from, to, t);
                    // Строим луч немного выше пола, чтобы ловить докупания
                    RaycastHit hit;
                    if (Physics.SphereCast(point + Vector3.up * 1f, 0.8f, (to - from).normalized, out hit, Vector3.Distance(point, to)))
                    {
                        // ЕслиHits - не игрок и не Null himself, возможно это дверь или стена
                        if (hit.transform != null && hit.transform != nullObject.transform)
                        {
                            // Проверяем, является ли объект дверью (имя содержит Door)
                            if (hit.transform.name.Contains("Door") || hit.transform.name.Contains("door"))
                            {
                                doorPosition = hit.point;
                                return true;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        private static void UpdateNull(float dt)
        {
            if (nullObject == null || player == null)
            {
                return;
            }'''

if old in content:
    content = content.replace(old, new)
    with open(os.path.join(script_dir, 'CheatNullStyle.cs'), 'w', encoding='utf-8') as f:
        f.write(content)
    print("Replaced UpdateNull header OK")
else:
    print("Old string NOT found for UpdateNull header")
    # Try to find
    idx = content.find("// Видит ли Null игрока")
    if idx >= 0:
        print("Found at index", idx)
