#!/usr/bin/env python3
import os

script_dir = os.path.dirname(os.path.abspath(__file__))
cs_file = os.path.join(script_dir, 'CheatNullStyle.cs')

with open(cs_file, 'r', encoding='utf-8') as f:
    content = f.read()

# ============================================================
# Fix 1: Make sure IsDoorInPath function is properly closed
# ============================================================
# The IsDoorInPath function should end with its closing brace and return false
# Currently they may be misplaced due to previous edits

# Find IsDoorInPath start
door_start = content.find('private static bool IsDoorInPath(Vector3 from, Vector3 to, out Vector3 doorPosition)')
if door_start >= 0:
    # Find where the function should end - just before OpenDoor
    # Look for the OpenDoor function we added
    open_door_pos = content.find('// Открывает дверь через SendMessage')
    if open_door_pos >= 0:
        # IsDoorInPath should end just before OpenDoor
        # Check if there's a rogue "return false;" and "}" after TryOpenDoorOnPath
        # Let's just ensure IsDoorInPath properly ends before OpenDoor
        
        # The section from door_start to open_door_pos should be the IsDoorInPath function
        # Plus OpenDoor and TryOpenDoorOnPath should come after
        
        # Let's verify the structure: IsDoorInPath -> OpenDoor -> TryOpenDoorOnPath -> UpdateNull
        # Print the structure
        section = content[door_start:open_door_pos]
        open_braces = section.count('{')
        close_braces = section.count('}')
        print(f"IsDoorInPath section: {len(section)} chars, open: {open_braces}, close: {close_braces}")
        
        # If open != close, we need to fix IsDoorInPath
        if open_braces != close_braces:
            print("Brace mismatch in IsDoorInPath - fixing")
            # Find the last "return false;" before OpenDoor and ensure it's properly placed
            # Plus find the closing brace
            
# ============================================================
# Fix 2: Ensure OpenDoor and TryOpenDoorOnPath functions exist and are correct
# ============================================================
# Check if OpenDoor function exists
open_door_key = '// Открывает дверь через SendMessage'
if open_door_key not in content:
    print("OpenDoor function NOT found - adding it")
    # Add it after IsDoorInPath
    # Find a good insertion point - after a function that ends with "}"
    # Let's insert before UpdateNull
    update_null_pos = content.find('        private static void UpdateNull(float dt)')
    if update_null_pos >= 0:
        # Insert OpenDoor + TryOpenDoorOnPath before UpdateNull
        new_functions = '''
        // Открывает дверь через SendMessage (универсальный способ Unity)
        private static void OpenDoor(GameObject doorGo)
        {
            try
            {
                if (doorGo != null)
                {
                    doorGo.SendMessage("Open", SendMessageOptions.DontRequireReceiver);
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
        }'''
        
        content = content[:update_null_pos] + new_functions + "\n\n" + content[update_null_pos:]
        print("Added OpenDoor + TryOpenDoorOnPath functions")
    else:
        print("Could not find UpdateNull to insert after")
else:
    print("OpenDoor function already exists")

# ============================================================
# Fix 3: Build the project
# ============================================================
with open(cs_file, 'w', encoding='utf-8') as f:
    f.write(content)

print("Fix script completed")
print(f"File written to {cs_file}")
print(f"Content length: {len(content)} chars")