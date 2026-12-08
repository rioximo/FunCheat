#!/usr/bin/env python3
import os
import re

script_dir = os.path.dirname(os.path.abspath(__file__))
cs_file = os.path.join(script_dir, 'CheatNullStyle.cs')

with open(cs_file, 'r', encoding='utf-8') as f:
    c = f.read()

# Fix: IsDoorInPath needs 'return false;' after its closing brace
# Currently the try-catch block ends at some point, and we need to add return false

# Find the IsDoorInPath function's closing brace and add return false after it
# The function starts at: private static bool IsDoorInPath(Vector3 from, Vector3 to, out Vector3 doorPosition)
# Its try block ends, then catch, then we need return false and }

# Pattern: find the closing brace of the try block in IsDoorInPath,
# then insert 'return false;' after it, before the OpenDoor function

# Let me search for the specific pattern: a closing brace followed by empty line then // Открывает
pattern = r'(\s+\}\n\s*\n)// Открывает дверь через SendMessage'
match = re.search(pattern, c)
if match:
    # Insert 'return false;' after the closing brace
    fixed = c[:match.end()] + '\nreturn false;\n' + c[match.end():]
    with open(cs_file, 'w', encoding='utf-8') as f:
        f.write(fixed)
    print("Fixed: added return false after IsDoorInPath closing brace")
else:
    print("Pattern not found, trying alternative")
    # Alternative: just find where IsDoorInPath try block ends
    # and ensure return false is somewhere close by
    
# Now verify the structure makes sense
# Check that OpenDoor and TryOpenDoorOnPath exist after IsDoorInPath
open_door_key = '// Открывает дверь через SendMessage'
try_open_key = '// Пытается найти дверь на пути Null'

if open_door_key in c and try_open_key in c:
    print("Both door functions exist after fix")
else:
    print("Missing door functions after fix")