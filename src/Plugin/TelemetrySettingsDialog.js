/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
(() => {
  const channel = __TELEMETRY_CHANNEL__;
  const initial = __TELEMETRY_SETTINGS__;
  const choices = {
    size: ['Size', ['Small', 'Medium', 'Large']],
    layout: ['Layout', ['Horizontal row', 'Vertical stack']],
    position: ['Position', [
      'Top left', 'Top center', 'Top right', 'Center left', 'Center', 'Center right',
      'Bottom left', 'Bottom center', 'Bottom right', 'Custom position'
    ]]
  };
  const colors = { textColor: 'Text', accentColor: 'Accent', backgroundColor: 'Background' };
  const toggle = (name, label, value = '') => `
    <label class="telemetry-setting"><input class="switch" type="checkbox" role="switch" name="${name}" value="${value}"> ${label}</label>`;
  const host = window.chrome.webview;
  const opener = document.activeElement;
  const dialog = document.createElement('dialog');
  dialog.id = 'amd-telemetry-settings';
  dialog.setAttribute('aria-labelledby', 'amd-telemetry-heading');
  dialog.innerHTML = `
    <style>
      #amd-telemetry-settings { width:min(760px,calc(100vw - 28px)); max-height:calc(100dvh - 24px); overflow:hidden; }
      #amd-telemetry-settings form { display:flex; flex-direction:column; max-height:calc(100dvh - 28px); }
      #amd-telemetry-settings header, #amd-telemetry-settings footer { flex:none; }
      #amd-telemetry-settings .telemetry-body { min-height:0; overflow:auto; padding:14px 15px; }
      #amd-telemetry-settings fieldset { min-inline-size:0; margin:0; padding:0; border:0; }
      #amd-telemetry-settings legend { padding:0; font-weight:600; }
      #amd-telemetry-settings .telemetry-top, #amd-telemetry-settings .telemetry-colors {
        display:grid; grid-template-columns:repeat(3,minmax(0,1fr)); gap:10px;
      }
      #amd-telemetry-settings .telemetry-controls { display:grid; gap:14px; }
      #amd-telemetry-settings .telemetry-setting { display:flex; align-items:center; gap:7px; margin:0; }
      #amd-telemetry-settings .telemetry-setting .switch { flex:none; }
      #amd-telemetry-settings .telemetry-checks { display:flex; flex-wrap:wrap; gap:9px 16px; margin-top:7px; }
      #amd-telemetry-settings .telemetry-field { min-width:0; }
      #amd-telemetry-settings .telemetry-field > span { display:block; margin-bottom:4px; color:var(--muted); }
      #amd-telemetry-settings .telemetry-choice > summary { min-width:0; }
      #amd-telemetry-settings .telemetry-choice > .menu {
        width:100%; min-width:0; max-width:100%; max-height:var(--telemetry-menu-height,none);
        overflow:auto; overscroll-behavior:contain; translate:none;
      }
      #amd-telemetry-settings .telemetry-choice[data-opens-above] > .menu {
        inset-block-start:auto; inset-block-end:calc(100% + 7px);
      }
      #amd-telemetry-settings input { accent-color:var(--accent); }
      #amd-telemetry-settings .accessibility-color-fields { display:flex; align-items:center; gap:6px; }
      #amd-telemetry-settings .accessibility-color-fields input[type="color"] {
        flex:none; min-width:0; height:35px; border:1px solid var(--line); border-radius:8px; background:var(--field);
      }
      #amd-telemetry-settings input[type="color"]::-webkit-color-swatch { border:1px solid var(--line); border-radius:4px; }
      #amd-telemetry-settings .accessibility-color-fields input[type="text"] { flex:1; min-width:0; }
      #amd-telemetry-settings .telemetry-opacity {
        display:grid; grid-template-columns:auto minmax(75px,1fr) minmax(38px,auto);
        align-items:center; gap:8px; margin-top:6px;
      }
      #amd-telemetry-settings .telemetry-opacity input { width:100%; margin:0; }
      #amd-telemetry-settings .telemetry-stage {
        display:grid; place-items:center; min-height:110px; margin-top:7px; padding:12px;
        border:1px solid var(--line); border-radius:8px; background:var(--field-dark); overflow:auto;
      }
      #amd-telemetry-settings .telemetry-stage.fullscreen { min-height:155px; }
      #amd-telemetry-settings .telemetry-sample {
        display:flex; gap:12px; align-items:center; justify-content:center; flex-wrap:wrap;
        border:1px solid; border-radius:7px; padding:8px 12px; text-align:center;
      }
      #amd-telemetry-settings .telemetry-sample.stack { display:grid; text-align:left; }
      #amd-telemetry-settings .telemetry-sample.stack .telemetry-metric { display:flex; justify-content:space-between; gap:18px; }
      #amd-telemetry-settings .telemetry-stage.fullscreen .telemetry-sample { width:100%; min-height:125px; }
      #amd-telemetry-settings .telemetry-metric strong { display:block; font-size:1.45em; font-variant-numeric:tabular-nums; }
      #amd-telemetry-settings .telemetry-hint { color:var(--muted); margin-top:7px; }
      @media (max-width:600px) {
        #amd-telemetry-settings .telemetry-top { grid-template-columns:1fr; }
      }
    </style>
    <form>
      <header><h2 id="amd-telemetry-heading">AMD Telemetry</h2></header>
      <div class="telemetry-body">
        <div class="telemetry-controls">
          <fieldset>
            <legend>Overlay</legend>
            <div class="telemetry-top">
              ${Object.entries(choices).map(([name, [label, options]]) => `
                <div class="telemetry-field">
                  <span>${label}</span>
                  <details class="dropdown choice-dropdown telemetry-choice">
                    <summary><span></span><span aria-hidden="true">▾</span></summary>
                    <div class="menu">
                      ${options.map((option, index) => `<button type="button" data-telemetry-choice="${index}">${option}</button>`).join('')}
                    </div>
                    <input type="hidden" name="${name}">
                  </details>
                </div>`).join('')}
            </div>
            <div class="telemetry-checks">
              ${toggle('autoStart', 'Show when launching Battlefront II')}
              ${toggle('fullscreen', 'Full-screen display')}
            </div>
          </fieldset>
          <fieldset>
            <legend>Counters</legend>
            <div class="telemetry-checks">
              ${toggle('counter', 'Hotspot', '1')}
              ${toggle('counter', 'Game FPS', '2')}
              ${toggle('counter', 'Generated FPS', '4')}
              ${toggle('counter', 'Displayed FPS', '8')}
            </div>
          </fieldset>
          <fieldset>
            <legend>Appearance</legend>
            <div class="telemetry-colors">
              ${Object.entries(colors).map(([name, label]) => `
                <div class="telemetry-field">
                  <span>${label}</span>
                  <div class="accessibility-color-fields">
                    <input type="color" name="${name}" aria-label="Pick ${label.toLowerCase()} color">
                    <input type="text" name="${name}Hex" aria-label="${label} color hex code"
                      spellcheck="false" autocomplete="off" maxlength="7" pattern="#[0-9a-fA-F]{6}" required>
                  </div>
                </div>`).join('')}
            </div>
            <div class="telemetry-checks">
              ${toggle('showBackground', 'Show background')}
              ${toggle('boldLabels', 'Bold labels')}
            </div>
            <label class="telemetry-opacity">Background opacity<input type="range" name="opacity" min="0" max="100"><output></output></label>
          </fieldset>
          <fieldset>
            <legend>Sample preview</legend>
            <div class="telemetry-stage"><div class="telemetry-sample"></div></div>
            <p class="telemetry-hint">Press Alt+T to move the overlay while it’s running.</p>
          </fieldset>
          <p class="warning" role="alert" hidden></p>
        </div>
      </div>
      <footer>
        <button type="button" data-telemetry-cancel>Cancel</button>
        <button type="submit" class="primary">Save</button>
      </footer>
    </form>`;

  const form = dialog.querySelector('form');
  const stage = dialog.querySelector('.telemetry-stage');
  const sample = stage.firstElementChild;
  const save = form.querySelector('[type="submit"]');
  const error = form.querySelector('[role="alert"]');
  const body = form.querySelector('.telemetry-body');
  const counters = [...form.querySelectorAll('input[name="counter"]')];
  const numbers = [...Object.keys(choices), 'opacity'];
  const switches = ['autoStart', 'fullscreen', 'showBackground', 'boldLabels'];
  for (const key of [...numbers, ...Object.keys(colors)]) form.elements[key].value = initial[key];
  for (const key of switches) form.elements[key].checked = initial[key];
  for (const counter of counters) counter.checked = Boolean(initial.counters & Number(counter.value));

  for (const key of Object.keys(colors)) {
    const swatch = form.elements[key];
    const hex = form.elements[key + 'Hex'];
    hex.value = swatch.value.toUpperCase();
    hex.addEventListener('input', () => {
      if (hex.validity.valid) swatch.value = hex.value;
    });
    swatch.addEventListener('input', () => { hex.value = swatch.value.toUpperCase(); });
  }

  function fitMenu(details) {
    if (!details.open) return;
    const bounds = body.getBoundingClientRect();
    const trigger = details.getBoundingClientRect();
    const below = bounds.bottom - trigger.bottom - 15;
    const above = trigger.top - bounds.top - 15;
    const menu = details.querySelector('.menu');
    const opensAbove = menu.scrollHeight > below && above > below;
    details.toggleAttribute('data-opens-above', opensAbove);
    menu.style.setProperty('--telemetry-menu-height', Math.max(0, opensAbove ? above : below) + 'px');
  }

  const menus = Object.entries(choices).map(([name, [label, options]]) => {
    const input = form.elements[name];
    const details = input.closest('details');
    const summary = details.querySelector('summary');
    const buttons = [...details.querySelectorAll('button')];
    function choose(index) {
      input.value = index;
      summary.firstElementChild.textContent = options[index];
      summary.setAttribute('aria-label', label + ': ' + options[index]);
      buttons.forEach((button, i) => button.setAttribute('aria-pressed', String(i === index)));
    }
    choose(Number(input.value));
    details.addEventListener('toggle', () => {
      if (!details.open) return;
      for (const other of menus) if (other !== details) other.open = false;
      fitMenu(details);
    });
    details.addEventListener('focusout', event => {
      if (!details.contains(event.relatedTarget)) details.open = false;
    });
    details.addEventListener('click', event => {
      const button = event.target.closest('[data-telemetry-choice]');
      if (!button) return;
      choose(Number(button.dataset.telemetryChoice));
      summary.focus();
      details.open = false;
      input.dispatchEvent(new Event('input', { bubbles: true }));
    });
    details.addEventListener('keydown', event => {
      if (event.key === 'Escape' && details.open) {
        event.preventDefault();
        summary.focus();
        details.open = false;
        return;
      }
      if (!['ArrowDown', 'ArrowUp', 'Home', 'End'].includes(event.key)) return;
      event.preventDefault();
      details.open = true;
      fitMenu(details);
      const current = buttons.indexOf(document.activeElement);
      let index = Number(input.value);
      if (event.key === 'Home') index = 0;
      else if (event.key === 'End') index = buttons.length - 1;
      else if (current >= 0) {
        const step = event.key === 'ArrowDown' ? 1 : -1;
        index = (current + step + buttons.length) % buttons.length;
      }
      buttons[index].focus();
    });
    return details;
  });
  dialog.addEventListener('pointerdown', event => {
    for (const details of menus) if (!details.contains(event.target)) details.open = false;
  });
  body.addEventListener('scroll', () => menus.forEach(fitMenu), { passive: true });

  function read() {
    const values = { counters: counters.reduce((mask, counter) => mask | (counter.checked ? Number(counter.value) : 0), 0) };
    for (const key of numbers) values[key] = Number(form.elements[key].value);
    for (const key of Object.keys(colors)) values[key] = form.elements[key].value;
    for (const key of switches) values[key] = form.elements[key].checked;
    return values;
  }

  function draw() {
    const draft = read();
    for (const details of menus) {
      if (draft.fullscreen) details.open = false;
      details.inert = draft.fullscreen;
    }
    form.elements.backgroundColor.disabled = form.elements.backgroundColorHex.disabled =
      form.elements.opacity.disabled = !draft.showBackground;
    form.querySelector('output').value = draft.opacity + '%';
    stage.classList.toggle('fullscreen', draft.fullscreen);
    sample.classList.toggle('stack', draft.layout === 1 && !draft.fullscreen);
    sample.replaceChildren();
    if (!draft.counters) {
      sample.removeAttribute('style');
      sample.textContent = 'Select a counter to preview it.';
      return;
    }
    sample.style.color = draft.textColor;
    sample.style.borderColor = draft.showBackground ? draft.accentColor : 'transparent';
    sample.style.background = draft.showBackground ? draft.backgroundColor
      + Math.round(draft.opacity * 2.55).toString(16).padStart(2, '0') : 'transparent';
    sample.style.fontSize = draft.fullscreen ? '1.15em' : ['.86em', '1em', '1.15em'][draft.size];
    const labels = ['HOTSPOT', 'GAME FPS', 'GEN FPS', 'DISPLAY FPS'];
    const examples = ['72 °C', '83', '79', '162'];
    for (let i = 0; i < labels.length; i++) {
      if (!(draft.counters & (1 << i))) continue;
      const metric = document.createElement('div');
      metric.className = 'telemetry-metric';
      const label = document.createElement('span');
      label.textContent = labels[i];
      label.style.fontWeight = draft.boldLabels ? '700' : '400';
      const value = document.createElement('strong');
      value.textContent = examples[i];
      value.style.color = draft.accentColor;
      metric.append(label, value);
      sample.append(metric);
    }
  }

  const receive = ({ data }) => {
    if (data === channel + 'saved') dialog.close();
    if (data === channel + 'save-failed') {
      save.disabled = false;
      error.textContent = 'Frosty couldn’t save the telemetry settings. Try again.';
      error.hidden = false;
    }
  };
  host.addEventListener('message', receive);
  dialog.addEventListener('close', () => {
    host.removeEventListener('message', receive);
    dialog.remove();
    if (opener?.isConnected) opener.focus();
    host.postMessage(channel + 'close');
  }, { once: true });
  form.querySelector('[data-telemetry-cancel]').addEventListener('click', () => dialog.close());
  form.addEventListener('input', () => { error.hidden = true; draw(); });
  form.addEventListener('submit', event => {
    event.preventDefault();
    const values = read();
    if (!values.counters) {
      error.textContent = 'Select at least one counter.';
      error.hidden = false;
      counters[0].focus();
      return;
    }
    save.disabled = true;
    error.hidden = true;
    host.postMessage(channel + 'save:' + JSON.stringify(values));
  });
  document.body.append(dialog);
  draw();
  dialog.showModal();
  (initial.fullscreen ? form.elements.fullscreen : menus[0].querySelector('summary')).focus();
  return true;
})()
