// Mostra somente os campos do perfil Cliente no cadastro.
const perfil = document.querySelector('[data-profile]');
if (perfil) {
    function atualizarPerfil() {
        document.querySelectorAll('[data-client-field]').forEach(campo => {
            campo.hidden = perfil.value !== 'Cliente';
            campo.querySelectorAll('input').forEach(input => input.disabled = campo.hidden);
        });
        const nome = document.querySelector('#Nome');
        if (nome) nome.maxLength = perfil.value === 'Administrador' ? 50 : 100;
    }
    perfil.addEventListener('change', atualizarPerfil);
    atualizarPerfil();
}

// Exibe uma prévia local da imagem, sem enviar nada antes do formulário.
const foto = document.querySelector('[data-photo-input]');
const previa = document.querySelector('[data-photo-preview]');
const marcador = document.querySelector('[data-photo-placeholder]');
if (foto && previa && marcador) {
    const original = previa.getAttribute('src');
    let urlTemporaria = null;
    foto.addEventListener('change', () => {
        if (urlTemporaria) URL.revokeObjectURL(urlTemporaria);
        urlTemporaria = null;
        const arquivo = foto.files[0];
        if (arquivo && arquivo.type.startsWith('image/') && arquivo.size <= 5 * 1024 * 1024) {
            urlTemporaria = URL.createObjectURL(arquivo);
            previa.src = urlTemporaria;
            previa.hidden = false;
            marcador.hidden = true;
        } else if (original) {
            previa.src = original;
            previa.hidden = false;
            marcador.hidden = true;
        } else {
            previa.removeAttribute('src');
            previa.hidden = true;
            marcador.hidden = false;
        }
    });
}

// Pede confirmação antes de enviar a exclusão via POST.
document.querySelectorAll('form[data-confirm]').forEach(form => {
    form.addEventListener('submit', evento => {
        if (!window.confirm(form.dataset.confirm)) evento.preventDefault();
    });
});
