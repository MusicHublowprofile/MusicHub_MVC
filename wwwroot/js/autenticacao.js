const checkboxAdmin = document.getElementById('SouAdministrador');
const camposAdmin = document.getElementById('camposAdministrador');
const camposCliente = document.getElementById('camposCliente');

if (checkboxAdmin && camposAdmin && camposCliente) {
    const codigo = document.getElementById('CodigoAdministrador');
    function atualizarPerfil() {
        const admin = checkboxAdmin.checked;
        camposAdmin.hidden = !admin;
        camposCliente.hidden = admin;
        codigo.disabled = !admin;
        codigo.required = admin;
        if (!admin) codigo.value = '';
        camposCliente.querySelectorAll('input').forEach(input => input.disabled = admin);
        checkboxAdmin.setAttribute('aria-expanded', String(admin));
    }
    checkboxAdmin.addEventListener('change', atualizarPerfil);
    atualizarPerfil();
}
