'use strict';

const mensagemMusica = document.querySelector('[data-status-musica]');
let prazoMensagem;
const pedidosCurtida = new Set();

function avisarMusica(texto) {
    clearTimeout(prazoMensagem);
    mensagemMusica.textContent = texto;
    prazoMensagem = setTimeout(() => { mensagemMusica.textContent = ''; }, 4500);
}

function posicionarMenu(menu) {
    const botao = menu.previousElementSibling;
    const origem = botao.getBoundingClientRect();
    const largura = document.documentElement.clientWidth;
    const altura = document.documentElement.clientHeight;
    const esquerda = Math.max(8, Math.min(origem.right - menu.offsetWidth, largura - menu.offsetWidth - 8));
    const abaixo = origem.bottom + 6;
    const acima = origem.top - menu.offsetHeight - 6;
    const topo = abaixo + menu.offsetHeight > altura && acima >= 8 ? acima : Math.min(abaixo, altura - menu.offsetHeight - 8);
    menu.style.setProperty('--menu-esquerda', esquerda + 'px');
    menu.style.setProperty('--menu-topo', Math.max(8, topo) + 'px');
}

document.addEventListener('toggle', evento => {
    const menu = evento.target;
    if (!menu.classList.contains('musica-acoes-menu')) return;
    const aberto = evento.newState === 'open';
    menu.previousElementSibling.setAttribute('aria-expanded', String(aberto));
    if (aberto) posicionarMenu(menu);
}, true);

function acompanharMenu() {
    const menu = document.querySelector('.musica-acoes-menu:popover-open');
    if (!menu) return;
    const botao = menu.previousElementSibling.getBoundingClientRect();
    if (botao.bottom < 0 || botao.top > window.innerHeight) menu.hidePopover();
    else posicionarMenu(menu);
}
window.addEventListener('resize', acompanharMenu);
window.addEventListener('scroll', acompanharMenu, { capture: true, passive: true });

document.addEventListener('click', async evento => {
    const atalho = evento.target.closest('[data-escolher-playlist]');
    if (!atalho || evento.ctrlKey || evento.metaKey || evento.shiftKey || evento.altKey) return;
    evento.preventDefault();

    const menu = atalho.closest('.musica-acoes-menu');
    const painel = menu.querySelector('[data-opcoes-playlist]');
    const form = painel.querySelector('form');
    const seletor = form.elements.idPlaylist;
    const nova = painel.querySelector('[data-nova-playlist]');
    const status = painel.querySelector('[data-status-opcoes]');
    painel.hidden = false;
    form.hidden = true;
    nova.hidden = true;
    status.textContent = 'Carregando playlists…';
    posicionarMenu(menu);
    try {
        const resposta = await fetch(atalho.href, { headers: { Accept: 'application/json' } });
        if (!resposta.ok || resposta.redirected) throw new Error();
        const playlists = await resposta.json();
        seletor.replaceChildren(new Option('Escolha uma playlist', ''));
        for (const playlist of playlists) {
            const opcao = new Option(playlist.nome + (playlist.adicionada ? ' (já adicionada)' : ''), playlist.id);
            opcao.disabled = playlist.adicionada;
            seletor.add(opcao);
        }
        nova.hidden = playlists.length > 0;
        form.hidden = playlists.length === 0;
        form.querySelector('button').disabled = playlists.every(p => p.adicionada);
        status.textContent = playlists.length === 0 ? 'Crie uma playlist para guardar esta música.' : '';
        if (menu.matches(':popover-open')) {
            posicionarMenu(menu);
            (form.hidden ? nova : seletor).focus({ preventScroll: true });
        }
    } catch {
        status.textContent = 'Não foi possível carregar suas playlists. Tente novamente.';
        if (menu.matches(':popover-open')) posicionarMenu(menu);
    }
});

function filtrarCurtidas() {
    const busca = document.querySelector('[data-busca-curtidas]');
    if (!busca) return;
    const normalizar = texto => texto.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
    const termo = normalizar(busca.value.trim());
    let encontrados = 0;
    const faixas = document.querySelectorAll('[data-faixa-curtida]');
    for (const faixa of faixas) {
        faixa.hidden = !normalizar(faixa.querySelector('.playlist-faixa-link').textContent).includes(termo);
        if (!faixa.hidden) encontrados++;
    }
    document.querySelector('[data-resultado-curtidas]').hidden = encontrados !== 0 || faixas.length === 0;
}
document.querySelector('[data-busca-curtidas]')?.addEventListener('input', filtrarCurtidas);

function textoQuantidade(quantidade) {
    return quantidade + (quantidade === 1 ? ' música' : ' músicas');
}

function atualizarCurtida(id, dados) {
    for (const form of document.querySelectorAll('[data-form-curtida]')) {
        if (form.elements.idMusica.value !== id) continue;
        form.elements.curtida.value = String(!dados.curtida);
        form.querySelector('[data-icone-curtida]').textContent = dados.curtida ? '♥' : '♡';
        form.querySelector('[data-texto-curtida]').textContent = dados.curtida
            ? 'Remover das músicas curtidas' : 'Adicionar às músicas curtidas';
    }
    for (const total of document.querySelectorAll('[data-total-curtidas]'))
        total.textContent = textoQuantidade(dados.resumo.quantidade);

    const pagina = document.querySelector('[data-playlist-curtidas]');
    if (!pagina || dados.curtida) return;
    pagina.querySelector('[data-duracao-curtidas]').textContent = dados.resumo.duracao;
    const faixa = pagina.querySelector('[data-faixa-curtida="' + id + '"]');
    faixa?.remove();
    const lista = pagina.querySelector('[data-lista-curtidas]');
    lista.hidden = !lista.querySelector('[data-faixa-curtida]');
    const vazio = pagina.querySelector('[data-sem-curtidas]');
    vazio.hidden = !lista.hidden;
    filtrarCurtidas();
    const foco = lista.hidden ? vazio.querySelector('a') :
        lista.querySelector('[data-faixa-curtida]:not([hidden]) .musica-acoes-botao') || lista.querySelector('input');
    foco.focus({ preventScroll: true });
}

function atualizarPlaylist(form, dados) {
    const faixa = form.closest('[data-faixa-playlist]');
    const pagina = faixa.closest('[data-playlist-detalhes]');
    const resumo = dados.resumo;
    faixa.remove();
    pagina.querySelector('[data-total-playlist]').textContent = textoQuantidade(resumo.quantidade);
    const duracao = pagina.querySelector('[data-duracao-playlist]');
    duracao.textContent = ' · ' + resumo.duracao;
    duracao.hidden = resumo.quantidade === 0;
    const lista = pagina.querySelector('[data-playlist-faixas]');
    lista.hidden = !lista.querySelector('[data-faixa-playlist]');
    pagina.querySelector('[data-adicionar-no-topo]').hidden = lista.hidden;
    const vazio = pagina.querySelector('[data-playlist-vazia]');
    vazio.hidden = !lista.hidden;
    (lista.hidden ? vazio.querySelector('a') : lista.querySelector('.musica-acoes-botao')).focus({ preventScroll: true });
}

document.addEventListener('submit', async evento => {
    const form = evento.target.closest('[data-form-curtida], [data-adicionar-playlist], [data-remover-playlist]');
    if (!form) return;
    evento.preventDefault();
    const botao = form.querySelector('button[type="submit"]');
    const curtida = form.matches('[data-form-curtida]');
    const id = form.elements.idMusica.value;
    if (botao.disabled || (curtida && pedidosCurtida.has(id))) return;
    const valores = new FormData(form);
    if (curtida) pedidosCurtida.add(id);
    botao.disabled = true;
    try {
        const resposta = await fetch(form.action, { method: 'POST', headers: { Accept: 'application/json' }, body: valores });
        const json = resposta.headers.get('content-type')?.includes('application/json');
        const dados = json ? await resposta.json() : null;
        if (!resposta.ok || resposta.redirected || !dados)
            throw new Error(dados?.mensagem || (resposta.status === 404 ? 'Esta música ou playlist não está mais disponível.' : 'Não foi possível concluir. Tente novamente.'));

        form.closest('.musica-acoes-menu')?.hidePopover();
        if (curtida) {
            atualizarCurtida(id, dados);
            avisarMusica(form.dataset.nome + (dados.curtida ? ' foi adicionada às curtidas.' : ' foi removida das curtidas.'));
        } else {
            if (form.matches('[data-remover-playlist]')) atualizarPlaylist(form, dados);
            if (form.matches('[data-adicionar-playlist]')) {
                const linha = form.closest('.playlist-linha');
                const direto = linha?.querySelector('[data-adicao-catalogo]');
                if (direto && direto.elements.idPlaylist.value === valores.get('idPlaylist')) {
                    const estado = document.createElement('span');
                    estado.className = 'texto-suave';
                    estado.textContent = 'Adicionada';
                    direto.replaceWith(estado);
                }
            }
            avisarMusica(dados.mensagem);
        }
    } catch (erro) {
        avisarMusica(erro instanceof TypeError ? 'Não foi possível conectar. Tente novamente.' : erro.message);
    } finally {
        if (curtida) pedidosCurtida.delete(id);
        botao.disabled = false;
    }
});

window.addEventListener('pageshow', evento => {
    if (evento.persisted && document.querySelector('.musica-acoes')) window.location.reload();
});
