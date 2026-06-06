const fs = require('fs');
const content = fs.readFileSync('C:/Users/15578/.claude/projects/D--Desktop-gitee-my-tower-defense/4c202312-74bd-43f2-9e77-d6e39b9eb9df.jsonl', 'utf-8');
const lines = content.split('\n');

// Track the current user prompt and what tools were called in response
let currentUserMsg = '';
let currentTools = [];
let out = '';
let toolCount = 0;

for (let i = 21174; i < lines.length; i++) {
  try {
    const o = JSON.parse(lines[i]);

    // Capture user messages
    if (o.type === 'user' && o.message) {
      // Save previous group if any
      if (currentTools.length > 0) {
        // Check if these are modification tools (exclude analyze_image, manage_camera, read_console, manage_editor)
        const modTools = currentTools.filter(t =>
          ['execute_code','manage_scriptable_object','manage_material','manage_asset','manage_gameobject','manage_prefabs','Edit','Write','execute_menu_item','refresh_unity'].includes(t.name)
        );
        if (modTools.length > 0) {
          out += `\n## After: ${currentUserMsg.slice(0,100)}\n`;
          modTools.forEach(t => {
            toolCount++;
            out += `  ${toolCount}. [${t.name}]`;
            if (t.path) out += ` ${t.path.slice(0,80)}`;
            if (t.detail) out += ` ${t.detail.slice(0,120)}`;
            out += '\n';
          });
        }
      }
      currentUserMsg = '';
      const items = o.message.content || [];
      items.forEach(item => {
        if (typeof item === 'string') currentUserMsg += item;
        else if (item.text) currentUserMsg += item.text;
        else if (item.tool_use_id) {} // skip tool results
      });
      currentTools = [];
    }

    // Capture assistant tool calls
    if (o.type === 'assistant' && o.message && o.message.content) {
      o.message.content.forEach(item => {
        if (item.type === 'tool_use') {
          const input = item.input || {};
          let path = input.file_path || input.path || input.material_path || '';
          if (!path && input.target) {
            path = typeof input.target === 'object' ? input.target.path || '' : input.target;
          }
          let detail = '';
          if (item.name === 'execute_code') {
            const code = (input.code || '').trim().slice(0,150);
            detail = code;
          } else if (item.name === 'manage_scriptable_object') {
            const patches = input.patches || [];
            detail = patches.map(p => (p.path||'') + '=' + JSON.stringify(p.value).slice(0,30)).join('; ');
          } else if (item.name === 'manage_material') {
            detail = (input.action||'') + ' ' + (input.property||'');
          } else if (item.name === 'Edit') {
            detail = 'old=' + (input.old_string||'').slice(0,60);
          } else if (item.name === 'manage_asset') {
            detail = (input.action||'');
          }
          currentTools.push({ name: item.name, path, detail });
        }
      });
    }

    // Also capture MCP tool calls (from tool results)
    if (o.message && o.attributionMcpTool) {
      // This is a tool result, check if it has the original input
    }
  } catch(e) {}
}

out += `\nTotal modification tool calls: ${toolCount}\n`;
fs.writeFileSync('D:/Desktop/gitee/my_tower_defense/extracted_tools_full.txt', out, 'utf-8');
console.log('Done, ' + toolCount + ' tool calls');
