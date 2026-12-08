import os
script_dir = os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(script_dir, 'CheatNullStyle.cs'), 'r', encoding='utf-8') as f:
    c = f.read()

# Find IsDoorInPath and add OpenDoor after it
start = c.find('private static bool IsDoorInPath')
if start < 0:
    print('IsDoorInPath not found')
    exit(1)

# Find the end of IsDoorInPath
search_end = c.find('        return false;\n        }\n\n        private static void UpdateNull', start)
if search_end < 0:
    search_end = c.find('        }\n\n        private static void UpdateNull', start)
    
if search_end < 0:
    print('Could not find end of IsDoorInPath')
    exit(1)

# The new function to insert
new_func = """
        // Открывает дверь через SendMessage (универсальный способ Unity)
        private static void OpenDoor(GameObject doorGo)
        {
            try
            {
                if (doorGo != null)
                {
                    // Способ 1: SendMessage - найдет метод Open у любых компонентов
                    doorGo.SendMessage("Open", SendMessageOptions.DontRequireReceiver);
                    
                    // Способ 2: Прямой вызов через reflection, если есть компонент Door
                    Door door = doorGo.GetComponent<Door>();
                    if (door != null)
                    {
                        System.Reflection.MethodInfo openMethod = door.GetType().GetMethod("Open");
                        if (openMethod != null)
                            openMethod.Invoke(door, null);
                    }
                }
            }
            catch (Exception) { }
        }

        // Пытается найти дверь на пути Null и открыть её
        private static void TryOpenDoorOnPath(Vector3 from, Vector3 to)
        {
            try
            {
                Vector3 doorPos = Vector3.zero;
                if (IsDoorInPath(from, to, out doorPos))
                {
                    // Нашли дверь - пытаемся открыть
                    // ИщемCollider дверей в радиусе 5 юнитов
                    Collider[] hits = Physics.OverlapSphere(doorPos, 5f);
                    foreach (var hit in hits)
                    {
                        if (hit.name.Contains("Door") || hit.name.Contains("door"))
                        {
                            OpenDoor(hit.gameObject);
                            break;
                        }
                    }
                }
            }
            catch (Exception) { }
        }"""

# Вставляем новую функцию после IsDoorInPath
before_func = c[:search_end]
after_func = c[search_end:]

c = before_func + new_func + after_func

with open(os.path.join(script_dir, 'CheatNullStyle.cs'), 'w', encoding='utf-8') as f:
    f.write(c)
print('Door functions added')