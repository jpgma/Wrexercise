// Moldura de celular na vertical para a revisão ao vivo (ver SKILL.md).
// Rode com javascript_tool numa aba aberta em http://localhost/LICENSE-arte.txt (ou na porta do Vite):
// o iframe precisa ser da mesma origem da aba, senão o script não enxerga o app.
const altura = Math.min(844, innerHeight);
document.documentElement.innerHTML =
  '<head><title>Revisão ao vivo</title></head>' +
  '<body style="margin:0;background:#111;display:flex;justify-content:center;align-items:flex-start">' +
  '<iframe id="tela" src="/" style="width:390px;height:' + altura + 'px;border:0;background:#fff"></iframe>' +
  "</body>";

const tela = document.getElementById("tela");
const assentar = (ms = 1200) => new Promise((r) => setTimeout(r, ms));

window.wx = {
  get doc() {
    return tela.contentDocument;
  },
  get win() {
    return tela.contentWindow;
  },
  // Navega sem recarregar o app, como um toque num link.
  async ir(caminho, ms) {
    const w = tela.contentWindow;
    w.history.pushState(null, "", caminho);
    w.dispatchEvent(new PopStateEvent("popstate"));
    await assentar(ms);
    return w.location.pathname + w.location.search;
  },
  async recarregar(caminho, ms = 2500) {
    tela.src = (caminho ?? tela.contentWindow.location.pathname);
    await assentar(ms);
    return tela.contentWindow.location.pathname;
  },
  rolar(alvo) {
    const d = tela.contentDocument;
    if (typeof alvo === "number") tela.contentWindow.scrollTo(0, alvo);
    else d.querySelector(alvo)?.scrollIntoView({ block: "center" });
    return tela.contentWindow.scrollY;
  },
  info() {
    const w = tela.contentWindow;
    const d = tela.contentDocument;
    const visivel = (e) => {
      const r = e.getBoundingClientRect();
      const s = w.getComputedStyle(e);
      return r.width > 0 && r.height > 0 && s.visibility !== "hidden" && s.opacity !== "0";
    };
    const nome = (e) =>
      (e.getAttribute("aria-label") || e.textContent || e.getAttribute("title") || e.tagName)
        .trim()
        .replace(/\s+/g, " ")
        .slice(0, 40);
    const alvos = [...d.querySelectorAll('a[href], button, input, select, textarea, [role="button"], summary')].filter(
      visivel,
    );
    const alvosPequenos = alvos
      .map((e) => ({ e, r: e.getBoundingClientRect() }))
      // `alvo-toque` aumenta a área do toque com um ::after, que o retângulo do elemento não mostra.
      .filter(({ e }) => !e.classList.contains("alvo-toque") && e.getAttribute("aria-hidden") !== "true")
      .filter(({ e, r }) => (r.width < 44 || r.height < 44) && !["checkbox", "radio"].includes(e.type))
      .map(({ e, r }) => `${nome(e)} (${Math.round(r.width)}×${Math.round(r.height)})`);
    const semNome = alvos
      .filter((e) => !["INPUT", "SELECT", "TEXTAREA"].includes(e.tagName))
      .filter((e) => !(e.getAttribute("aria-label") || e.textContent.trim() || e.getAttribute("title")))
      .map((e) => e.outerHTML.slice(0, 80));
    const cortados = [...d.querySelectorAll("body *")]
      .filter((e) => e.children.length === 0 && e.textContent.trim() && visivel(e))
      .filter((e) => e.scrollWidth > e.clientWidth + 1 && w.getComputedStyle(e).overflow !== "visible")
      .map(nome);
    const foco = d.activeElement && d.activeElement !== d.body ? nome(d.activeElement) : null;
    return {
      caminho: w.location.pathname + w.location.search,
      tela: `${w.innerWidth}×${w.innerHeight}`,
      alturaDaPagina: d.documentElement.scrollHeight,
      rolagem: w.scrollY,
      rolagemHorizontal: d.documentElement.scrollWidth > w.innerWidth,
      titulo: d.querySelector("h1")?.textContent.trim() ?? null,
      foco,
      alvosPequenos: [...new Set(alvosPequenos)].slice(0, 25),
      botoesSemNome: semNome.slice(0, 10),
      textosCortados: [...new Set(cortados)].slice(0, 15),
    };
  },
};

await assentar(2500);
window.wx.info();
