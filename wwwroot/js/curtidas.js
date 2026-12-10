'use strict';

document.addEventListener('submit', async evento => {
    const form = evento.target.closest('[data-form-curtida]');
    if (!form) return;

    evento.preventDefault();
    const botao = form.querySelector('button');
    const status = document.querySelector('[data-status-curtida]');
    if (botao.disabled) return;

    botao.disabled = true;
    try {
        const resposta = await fetch(form.action, {
            method: 'POST',
            headers: { Accept: 'application/json' },
            body: new FormData(form)
        });

        if (resposta.redirected) {
            window.location.assign(resposta.url);
            return;
        }
        if (!resposta.ok) {
            status.textContent = resposta.status === 404
                ? 'Esta música não está mais disponível.'
                : 'Não foi possível atualizar a curtida. Tente atualizar a página.';
            return;
        }

        const { curtida } = await resposta.json();
        const nome = form.dataset.nome;
        const linha = form.closest('[data-faixa-curtida]');

        if (!curtida && linha) {
            const foco = linha.nextElementSibling?.querySelector('button')
                ?? linha.previousElementSibling?.querySelector('button');
            linha.remove();
            const secao = document.querySelector('[data-curtidas]');
            const quantidade = secao.querySelectorAll('[data-faixa-curtida]').length;
            const vazio = secao.querySelector('[data-sem-curtidas]');
            secao.querySelector('[data-lista-curtidas]').hidden = quantidade === 0;
            vazio.hidden = quantidade !== 0;
            document.querySelector('[data-total-curtidas]').textContent =
                quantidade + (quantidade === 1 ? ' música' : ' músicas');
            (foco ?? vazio.querySelector('a')).focus();
        } else {
            form.elements.curtida.value = String(!curtida);
            botao.setAttribute('aria-pressed', String(curtida));
            botao.setAttribute('aria-label', (curtida ? 'Descurtir ' : 'Curtir ') + nome);
            botao.querySelector('span').textContent = curtida ? '♥' : '♡';
        }

        status.textContent = curtida ? nome + ' foi adicionada às curtidas.' : nome + ' foi removida das curtidas.';
    } catch {
        status.textContent = 'Não foi possível atualizar a curtida. Confira a conexão e tente novamente.';
    } finally {
        botao.disabled = false;
    }
});

window.addEventListener('pageshow', evento => {
    // Páginas restauradas pelo histórico podem ter sido renderizadas antes de outra curtida.
    if (evento.persisted) window.location.reload();
});
