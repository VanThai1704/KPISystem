// Hỗ trợ lưu JWT cho Blazor WebAssembly (không dùng framework UI khác).
window.authStorage = {
    setToken: function (key, value) {
        localStorage.setItem(key, value);
    },
    getToken: function (key) {
        return localStorage.getItem(key);
    },
    removeToken: function (key) {
        localStorage.removeItem(key);
    }
};

window.kpiDownloadFile = function (fileName, contentType, base64) {
    const link = document.createElement('a');
    link.download = fileName;
    link.href = 'data:' + contentType + ';base64,' + base64;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
};
