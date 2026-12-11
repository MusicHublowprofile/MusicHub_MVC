const checkboxAdmin = document.getElementById('SouAdministrador');
const camposAdmin = document.getElementById('camposAdministrador');

if (checkboxAdmin && camposAdmin) {
    const codigo = document.getElementById('CodigoAdministrador');
    const nomeUsuario = document.getElementById('NomeUsuario');
    function atualizarPerfil() {
        const admin = checkboxAdmin.checked;
        camposAdmin.hidden = !admin;
        codigo.disabled = !admin;
        codigo.required = admin;
        if (!admin) codigo.value = '';
        nomeUsuario.maxLength = admin ? 50 : 100;
    }
    checkboxAdmin.addEventListener('change', atualizarPerfil);
    atualizarPerfil();
}
