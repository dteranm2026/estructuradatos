// Descarga un archivo de texto (usado para exportar el reporte CSV) sin
// necesitar un endpoint HTTP adicional: arma un Blob en el navegador y
// simula el clic en un enlace de descarga.
window.descargarArchivo = (nombreArchivo, contenido) => {
    const blob = new Blob([contenido], { type: "text/csv;charset=utf-8;" });
    const url = URL.createObjectURL(blob);
    const enlace = document.createElement("a");
    enlace.href = url;
    enlace.download = nombreArchivo;
    document.body.appendChild(enlace);
    enlace.click();
    document.body.removeChild(enlace);
    URL.revokeObjectURL(url);
};
