import os
script_dir = os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(script_dir, 'CheatNullStyle.cs'), 'r', encoding='utf-8') as f:
    content = f.read()

# Find and replace the UpdateNull function entirely
# The function starts after "private static void UpdateNull(float dt)\n{" and ends at the next major section
# Let me find the exact boundaries

# First, let me find where UpdateNull begins and ends
start_marker = "        private static void UpdateNull(float dt)\n        {"
# Find it
idx = content.find(start_marker)
if idx < 0:
    print("Could not find UpdateNull start marker")
    # Try without the leading spaces
    start_marker2 = "private static void UpdateNull(float dt)"
    idx = content.find(start_marker2)
    if idx < 0:
        print("Could not find UpdateNull at all")
    else:
        print("Found at different index", idx)
else:
    print("Found UpdateNull at index", idx)
    # Now find the end - look for the next major function or class member
    # Look for patterns like "private static", "public static", etc. that would indicate a new function
    # Or look for the Phase.Chase case closer
    
    # Let me search for the catch-up code after UpdateNull
    # The function ends before "        }" that closes it, followed by blank lines and another function
    
    # Let me just replace from the marker to the line with "Vector3 current = nullObject.transform.position;"
    # which appears after the UpdateNull function
    
    # Actually, let me find "Vector3 current = nullObject.transform.position;" after UpdateNull
    idx2 = content.find("            Vector3 current = nullObject.transform.position;")
    if idx2 >= 0:
        # Check if this is after our start marker
        if idx2 > idx:
            print("Found the line that ends UpdateNull at index", idx2)
            # Replace from idx to idx2 (exclusive) with new code
            new_func = """        private static void UpdateNull(float dt)
        {
            if (nullObject == null || player == null)
            {
                return;
            }

            // Слух: Null быстро бежит туда, где шумно (бег игрока, сбор тетрадей и т.п.).
            float moveSpeed = 0f;
            if (hasLastPlayerPos && dt > 0f)
            {
                moveSpeed = (player.transform.position - lastPlayerPos).magnitude / dt;
            }
            lastPlayerPos = player.transform.position;
            hasLastPlayerPos = true;

            bool noisy = moveSpeed > 3f;
            if (manager != null)
            {
                if (manager.FoundNotebooks != lastFoundNotebooks)
                {
                    noisy = true;
                    lastFoundNotebooks = manager.FoundNotebooks;
                }
            }
            if (noisy)
            {
                heardTimer = 3f;
                lastHeardPos = player.transform.position;
            }
            else if (heardTimer > 0f)
            {
                heardTimer -= dt;
            }

            // Видит игрока только вблизи и без стены между ними.
            bool sees = false;
            float distToPlayer = Vector3.Distance(nullObject.transform.position, player.transform.position);
            if (distToPlayer <= 25f && CanSeePlayer())
            {
                sees = true;
            }
            if (sees || heardTimer > 0f)
            {
                nullChaseTimer = 4f;
            }
            else if (nullChaseTimer > 0f)
            {
                nullChaseTimer -= dt;
            }

            bool chasing = nullChaseTimer > 0f;
            Vector3 target;
            if (chasing)
            {
                target = (sees || heardTimer <= 0f) ? player.transform.position : lastHeardPos;
            }
            else
            {
                // Постоянный поиск по всей школе: выбираем новую точку каждые 5-8 сек,
                // чтобы Null не стоял на месте. Если застрял — идём к игроку.
                nullSearchTimer -= dt;
                if (!nullHasSearchPos || nullSearchTimer <= 0f ||
                    (nullObject.transform.position - nullSearchPos).sqrMagnitude < 4f)
                {
                    // Пытаемся найти новую клетку с попытайками, чтобы не зациклиться.
                    Cell c = null;
                    for (int attempt = 0; attempt < 20 && c == null; attempt++)
                    {
                        try
                        {
                            Cell cand = ec.RandomCell(false, false, true);
                            if (cand != null && IsGoodEventCell(cand))
                            {
                                c = cand;
                            }
                        }
                        catch (Exception)
                        {
                        }
                    }
                    if (c != null)
                    {
                        nullSearchPos = c.CenterWorldPosition;
                        nullSearchPos.y = GetPlayerFeetY();
                        nullHasSearchPos = true;
                    }
                    else
                    {
                        // Если не нашли подходящую клетку — остаёмся рядом с игроком.
                        nullSearchPos = player.transform.position;
                        nullSearchPos.y = GetPlayerFeetY();
                        nullHasSearchPos = true;
                    }
                    nullSearchTimer = 5f + Rand() * 3f;  // короче: 5-8 сек на точку
                }
                target = nullHasSearchPos ? nullSearchPos : player.transform.position;
            }

            float speed = Mathf.Min(NullBaseSpeed + chaseTime * 0.12f, NullMaxSpeed);
            if (!chasing)
            {
                speed *= 0.75f;
            }
            if (heardTimer > 0f)
            {
                // Услышал шум: резкий рывок к источнику.
                speed = NullMaxSpeed * 1.5f;
            }

            // Движение: используем NavMeshAgent, если доступен, иначе прямое движение
            bool navigated = false;
            if (nullAgent != null && nullAgent.enabled)
            {
                try
                {
                    if (nullAgent.isOnNavMesh)
                    {
                        nullAgent.speed = speed;
                        // Проверяем, есть ли дверь на пути
                        Vector3 doorPos = Vector3.zero;
                        if (IsDoorInPath(nullObject.transform.position, target, out doorPos))
                        {
                            // Есть дверь на пути - пытаемсяойти вокруг или через неё
                            // Просто установимdestination, NavMeshAgent сам справится или мы пойдём вокруг
                        }
                        nullAgent.SetDestination(target);
                        navigated = true;
                    }
                    else
                    {
                        Vector3 here = nullObject.transform.position;
                        NavMeshHit hit;
                        if (NavMesh.SamplePosition(here, out hit, 30f, NavMesh.AllAreas))
                        {
                            nullAgent.Warp(hit.position);
                        }
                    }
                }
                catch (Exception)
                {
                }
            }

            if (!navigated)
            {
                // Запасной вариант: прямое движение к цели
                Vector3 pos = nullObject.transform.position;
                Vector3 flatTarget = new Vector3(target.x, pos.y, target.z);
                pos = Vector3.MoveTowards(pos, flatTarget, speed * dt);
                pos.y = GetPlayerFeetY();
                nullObject.transform.position = pos;
            }

            // Проверка захвата
            Vector3 current = nullObject.transform.position;
            float dx = current.x - player.transform.position.x;
            float dz = current.z - player.transform.position.z;
            if (dx * dx + dz * dz <= NullCatchDistance * NullCatchDistance)
            {
                Catch();
            }
        }"""

            # Be careful with the replacement - need exact match
            old_func_start = content[idx:idx2]
            if old_func_start.startswith("        private static void UpdateNull(float dt)\n        {"):
                content = content[:idx] + new_func + content[idx2:]
                with open(os.path.join(script_dir, 'CheatNullStyle.cs'), 'w', encoding='utf-8') as f:
                    f.write(content)
                print("Replaced UpdateNull function OK")
            else:
                print("Start marker mismatch, content starts with:", repr(old_func_start[:50]))
        else:
            print("Could not find ending line after UpdateNull")
    else:
        print("Could not find ending line")
