#!/usr/bin/env python3
import os
script_dir = os.path.dirname(os.path.abspath(__file__))
cs_file = os.path.join(script_dir, 'CheatNullStyle.cs')

with open(cs_file, 'r', encoding='utf-8') as f:
    c = f.read()

update_null_pos = c.find('        private static void UpdateNull(float dt)')
if update_null_pos >= 0:
    door_funcs = """
        // Открывает дверь, пытаясь вызвать метод Open у компонента Door
        private static void OpenDoor(GameObject doorGo)
        {
            try
            {
                if (doorGo == null) return;
                
                // Способ 1: Прямой вызов метода Open через reflection
                Door door = doorGo.GetComponent<Door>();
                if (door != null)
                {
                    // Пытаемся найти метод Open
                    System.Reflection.MethodInfo openMethod = door.GetType().GetMethod("Open");
                    if (openMethod != null)
                    {
                        openMethod.Invoke(door, null);
                        return;
                    }
                    
                    // Пробуем найти методы с похожими названиями
                    foreach (var method in door.GetType().GetMethods())
                    {
                        if (method.Name.ToLower().Contains("open") || method.Name.ToLower().Contains("forceopen"))
                        {
                            method.Invoke(door, null);
                            return;
                        }
                    }
                }
                
                // Способ 2: SendMessage (универсальный способ Unity)
                // Отправляем сообщение о открытии двери
                doorGo.SendMessage("Open", SendMessageOptions.DontRequireReceiver);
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
                    // ИщемCollider дверей в радиусе 5 юнитов от точки пересечения луча
                    Collider[] hits = Physics.OverlapSphere(doorPos, 5f);
                    foreach (var hit in hits)
                    {
                        if (hit.name.Contains("Door") || hit.name.Contains("door"))
                        {
                            OpenDoor(hit.gameObject);
                            // После открытия немного ждем, чтобы Null мог пройти
                            // (не блокируем цикл, просто продолжаем движение)
                            break;
                        }
                    }
                }
            }
            catch (Exception) { }
        }"""
    
    c = c[:update_null_pos] + door_funcs + "\n\n" + c[update_null_pos:]
    with open(os.path.join(script_dir, 'CheatNullStyle.cs'), 'w', encoding='utf-8') as f:
        f.write(c)
    print("Added door opening functions")
else:
    print("Could not find UpdateNull position")