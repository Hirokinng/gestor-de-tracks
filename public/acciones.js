// Delegación de eventos: la CSP no permite manejadores onclick en línea.
document.addEventListener('click', evento => {
    const elemento = evento.target.closest('[data-accion]');
    if (!elemento) return;
    const accion = elemento.dataset.accion;
    const idPista = () => elemento.closest('[data-pista]')?.dataset.pista;
    switch (accion) {
        case 'verDetalle': verDetalle(idPista()); break;
        case 'abrirModalEdicion': abrirModalEdicion(idPista()); break;
        case 'prepararEliminar': prepararEliminar(idPista()); break;
        case 'cerrarModal': cerrarModal(elemento); break;
        case 'nuevaPista': nuevaPista(); break;
        case 'limpiarGeneros': limpiarGeneros(); break;
        case 'obtenerGeneros': obtenerGeneros(); break;
        case 'limpiarBusqueda': limpiarBusqueda(); break;
        case 'obtenerPistas': obtenerPistas(); break;
        case 'confirmarEliminar': confirmarEliminar(); break;
    }
});
