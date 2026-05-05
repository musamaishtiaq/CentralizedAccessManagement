$(document).ready(function () {
    $('.form-image').click(function () { $('#customFile').trigger('click'); });

    // selectpicker
    if ($.fn.selectpicker) {
        $(function () {
            $('.selectpicker').selectpicker();
        });
    }

    jQueryModalGet = (url, title) => {
        try {
            $.ajax({
                type: 'GET',
                url: url,
                contentType: false,
                processData: false,
                success: function (res) {
                    if (res.isValid) {
                        if (res.html && res.html.trim().length > 0) {
                            $('#form-modal .modal-body').html(res.html);
                            $('#form-modal .modal-title').html(title);
                            $('#form-modal').modal('show');
                        }
                    } else {
                        toastNotifyError(res.error);
                    }
                },
                error: function (err) {
                    toastNotifyError("An error occurred on server while processing your request.");
                }
            })
            //to prevent default form submit event
            return false;
        } catch (ex) {
            console.log(ex)
        }
    }

    jQueryModalPost = form => {
        try {
            if (!$(form).valid()) {
                return false;
            }

            $.ajax({
                type: 'POST',
                url: form.action,
                data: new FormData(form),
                contentType: false,
                processData: false,
                success: function (res) {
                    if (res.isValid) {
                        $('#form-modal').modal('hide');
                        if (res.html && res.html.trim().length > 0) {
                            $('#viewAll').html(res.html);
                        }
                    } else {
                        $('#form-modal .modal-body').html(res.html);
                    }
                },
                error: function (err) {
                    console.log(err)
                }
            });
            return false;
        } catch (ex) {
            console.log(ex)
        }
        //prevent default form submit event
        return false;
    }

    jQueryModalDelete = form => {
        if (confirm('Are you sure to delete this record?')) {
            try {
                $.ajax({
                    type: 'POST',
                    url: form.action,
                    data: new FormData(form),
                    contentType: false,
                    processData: false,
                    success: function (res) {
                        if (res.isValid) {
                            $('#viewAll').html(res.html);
                        } else {
                            toastNotifyError(res.error);
                        }
                    },
                    error: function (err) {
                        toastNotifyError("An error occurred on server while processing your request.");
                    }
                })
            } catch (ex) {
                console.log(ex)
            }
        }
        //prevent default form submit event
        return false;
    }
    jQueryModalDeleteBootbox = form => {
        bootbox.confirm({
            title: "<i class='bx bx-error-circle text-danger'></i> Delete Confirmation",
            message: "<div class='text-center'>" +
                "<i class='bx bx-trash bx-lg text-danger mb-3' style='font-size: 4rem;'></i>" +
                "<p class='fs-5'>Are you sure you want to delete this record?</p>" +
                "<p class='text-muted'>This action cannot be undone.</p>" +
                "</div>",
            centerVertical: true,
            backdrop: true,
            closeButton: false,
            className: 'delete-confirm-modal',
            buttons: {
                cancel: {
                    label: '<i class="bx bx-x me-1"></i>No, Keep It',
                    className: 'btn-outline-secondary btn-lg px-4'
                },
                confirm: {
                    label: '<i class="bx bx-trash me-1"></i>Yes, Delete It',
                    className: 'btn-danger btn-lg px-4'
                }
            },
            callback: function (result) {
                if (result) {
                    $.ajax({
                        type: 'POST',
                        url: form.action,
                        data: new FormData(form),
                        contentType: false,
                        processData: false,
                        success: function (res) {
                            if (res.isValid) {
                                $('#viewAll').html(res.html);
                            } else {
                                toastNotifyError(res.error);
                            }
                        },
                        error: function () {
                            toastNotifyError("Server error occurred while deleting.");
                        }
                    });
                }
            }
        });

        return false;
    }

    jQueryModalCloseOrderBootbox = form => {
        bootbox.confirm({
            title: "<i class='bx bx-error-circle text-warning'></i> Close Order Confirmation",
            message: "<div class='text-center'>" +
                "<i class='bx bx-x-circle bx-lg text-warning mb-3' style='font-size: 4rem;'></i>" +
                "<p class='fs-5'>Are you sure you want to close this order?</p>" +
                "<p class='text-muted'>SSCCs will be unassigned and available for reuse.</p>" +
                "</div>",
            centerVertical: true,
            backdrop: true,
            closeButton: false,
            className: 'close-confirm-modal',
            buttons: {
                cancel: {
                    label: '<i class="bx bx-x me-1"></i>No, Keep Open',
                    className: 'btn-outline-secondary btn-lg px-4'
                },
                confirm: {
                    label: '<i class="bx bx-check-circle me-1"></i>Yes, Close It',
                    className: 'btn-warning btn-lg px-4'
                }
            },
            callback: function (result) {
                if (result) {
                    $.ajax({
                        type: 'POST',
                        url: form.action,
                        data: new FormData(form),
                        contentType: false,
                        processData: false,
                        success: function (res) {
                            if (res.isValid) {
                                $('#viewAll').html(res.html);
                                if (typeof table !== 'undefined') {
                                    table.ajax.reload(null, false);
                                }
                            } else {
                                toastNotifyError(res.error);
                            }
                        },
                        error: function () {
                            toastNotifyError("Server error occurred while closing the order.");
                        }
                    });
                }
            }
        });

        return false;
    }

    confirmStatusChange = function (formId, message, isActivating) {
        var icon = isActivating ? "bx-toggle-right text-success" : "bx-toggle-left text-danger";
        var titleIconColor = isActivating ? "text-success" : "text-danger";
        bootbox.confirm({
            title: `<i class='bx ${icon} ${titleIconColor}' style='font-size: 2rem;'></i> Confirm Status Change`,
            message:
                `<div class='text-center'>
                <i class='bx ${icon} mb-3' style='font-size: 4rem;'></i>
                <p class='fs-5'>${message}</p>
                <p class='text-muted'>You can change this again later.</p>
            </div>`,
            centerVertical: true,
            backdrop: true,
            closeButton: false,
            className: 'status-confirm-modal',
            buttons: {
                cancel: {
                    label: '<i class="bx bx-x me-1"></i>Cancel',
                    className: 'btn-outline-secondary btn-lg px-4'
                },
                confirm: {
                    label: '<i class="bx bx-check me-1"></i>Yes, Continue',
                    className: isActivating ? 'btn-success btn-lg px-4' : 'btn-danger btn-lg px-4'
                }
            },
            callback: function (result) {
                if (result) {
                    document.getElementById(formId).submit();
                }
            }
        });
    };

    confirmGenerateKey = function (formId) {
        bootbox.confirm({
            title: "<i class='bx bx-key text-primary'></i> Generate New API Key",
            message:
                "<div class='text-center'>" +
                "<i class='bx bx-key bx-lg text-primary mb-3' style='font-size: 4rem;'></i>" +
                "<p class='fs-5'>Are you sure you want to generate a new API key?</p>" +
                "<p class='text-muted'>This will <b>replace</b> the existing key and cannot be undone.</p>" +
                "</div>",
            centerVertical: true,
            backdrop: true,
            closeButton: false,
            buttons: {
                cancel: {
                    label: '<i class="bx bx-x me-1"></i>Cancel',
                    className: 'btn-outline-secondary btn-lg px-4'
                },
                confirm: {
                    label: '<i class="bx bx-key me-1"></i>Generate',
                    className: 'btn-primary btn-lg px-4'
                }
            },
            callback: function (result) {
                if (result) {
                    document.getElementById(formId).submit();
                }
            }
        });
    };

    confirmGenerateAuthKey = function (formId) {
        bootbox.confirm({
            title: "<i class='bx bx-key text-primary'></i> Generate New Auth Key",
            message:
                "<div class='text-center'>" +
                "<i class='bx bx-key bx-lg text-primary mb-3' style='font-size: 4rem;'></i>" +
                "<p class='fs-5'>Are you sure you want to generate a new Auth key?</p>" +
                "<p class='text-muted'>This will <b>replace</b> the existing auth key and cannot be undone.</p>" +
                "</div>",
            centerVertical: true,
            backdrop: true,
            closeButton: false,
            buttons: {
                cancel: {
                    label: '<i class="bx bx-x me-1"></i>Cancel',
                    className: 'btn-outline-secondary btn-lg px-4'
                },
                confirm: {
                    label: '<i class="bx bx-key me-1"></i>Generate',
                    className: 'btn-primary btn-lg px-4'
                }
            },
            callback: function (result) {
                if (result) {
                    document.getElementById(formId).submit();
                }
            }
        });
    };

    jQueryModalCancelOrderBootbox = (form, message) => {
        bootbox.confirm({
            title: "<i class='bx bx-error-circle text-warning'></i> Cancel Order Confirmation",
            message: "<div class='text-center'>" +
                "<i class='bx bx-dots-horizontal-rounded bx-lg text-warning mb-3' style='font-size: 4rem;'></i>" +
                "<p class='fs-5'>" + message + "</p>" +
                "</div>",
            centerVertical: true,
            backdrop: true,
            closeButton: false,
            className: 'cancel-confirm-modal',
            buttons: {
                cancel: {
                    label: '<i class="bx bx-x me-1"></i>No, Keep It',
                    className: 'btn-outline-secondary btn-lg px-4'
                },
                confirm: {
                    label: '<i class="bx bx-check-circle me-1"></i>Yes, Cancel It',
                    className: 'btn-warning btn-lg px-4'
                }
            },
            callback: function (result) {
                if (result) {
                    $.ajax({
                        type: 'POST',
                        url: form.action,
                        data: new FormData(form),
                        contentType: false,
                        processData: false,
                        success: function (res) {
                            if (res.isValid) {
                                $('#viewAll').html(res.html);
                            } else {
                                toastNotifyError(res.error);
                            }
                        },
                        error: function () {
                            toastNotifyError("Server error occurred while cancelling the order.");
                        }
                    });
                }
            }
        });

        return false;
    }
});