(() => {
    const dropZone = document.getElementById('dropZone');
    const fileInput = document.getElementById('fileInput');
    const btnValidate = document.getElementById('btnValidate');
    const btnClearFile = document.getElementById('btnClearFile');
    const selectedFileActions = document.getElementById('selectedFileActions');
    const btnSpinner = document.getElementById('btnSpinner');
    const btnValidateIcon = document.getElementById('btnValidateIcon');
    const errorAlert = document.getElementById('errorAlert');
    const resultsContainer = document.getElementById('resultsContainer');
    const liveAnnouncer = document.getElementById('liveAnnouncer');

    let selectedFile = null;
    let currentResponse = null;
    let activeDocIndex = 0;

    const svgCheck = '<svg class="icon-svg icon-sm text-success" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"></path><polyline points="22 4 12 14.01 9 11.01"></polyline></svg>';
    const svgCross = '<svg class="icon-svg icon-sm text-danger" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="10"></circle><line x1="15" y1="9" x2="9" y2="15"></line><line x1="9" y1="9" x2="15" y2="15"></line></svg>';
    const svgWarn = '<svg class="icon-svg icon-sm text-warning" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m21.73 18-8-14a2 2 0 0 0-3.48 0l-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.73-3Z"></path><line x1="12" y1="9" x2="12" y2="13"></line><line x1="12" y1="17" x2="12.01" y2="17"></line></svg>';
    const svgMinus = '<svg class="icon-svg icon-sm text-secondary" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="10"></circle><line x1="8" y1="12" x2="16" y2="12"></line></svg>';

    function setSelectedFile(file) {
        selectedFile = file;
        errorAlert.classList.add('d-none');

        if (file) {
            dropZone.classList.add('has-file');
            document.getElementById('dropZoneTitle').textContent = file.name;
            const sizeLabel = file.size >= 1024 * 1024
                ? `${(file.size / (1024 * 1024)).toFixed(2)} MB`
                : `${(file.size / 1024).toFixed(1)} KB`;
            document.getElementById('dropZoneSubtitle').textContent = `Seçilen dosya boyutu: ${sizeLabel}`;
            selectedFileActions.classList.remove('d-none');
            btnValidate.disabled = false;
            liveAnnouncer.textContent = `${file.name} seçildi.`;
        } else {
            fileInput.value = '';
            dropZone.classList.remove('has-file');
            document.getElementById('dropZoneTitle').textContent = 'XML veya ZIP dosyanızı buraya sürükleyin veya seçin';
            document.getElementById('dropZoneSubtitle').innerHTML = 'Desteklenen formatlar: <code>.xml</code>, <code>.zip</code> · Maksimum 50 MB';
            selectedFileActions.classList.add('d-none');
            btnValidate.disabled = true;
        }
    }

    dropZone.addEventListener('click', (e) => {
        if (e.target.closest('#btnClearFile')) return;
        fileInput.click();
    });

    dropZone.addEventListener('keydown', (e) => {
        if ((e.key === 'Enter' || e.key === ' ') && !e.target.closest('#btnClearFile')) {
            e.preventDefault();
            fileInput.click();
        }
    });

    btnClearFile.addEventListener('click', (e) => {
        e.stopPropagation();
        setSelectedFile(null);
        resultsContainer.classList.add('d-none');
    });

    fileInput.addEventListener('change', (e) => {
        if (e.target.files.length > 0) setSelectedFile(e.target.files[0]);
    });

    dropZone.addEventListener('dragover', (e) => {
        e.preventDefault();
        dropZone.classList.add('drag-over');
    });
    dropZone.addEventListener('dragleave', () => dropZone.classList.remove('drag-over'));
    dropZone.addEventListener('drop', (e) => {
        e.preventDefault();
        dropZone.classList.remove('drag-over');
        if (e.dataTransfer.files.length > 0) setSelectedFile(e.dataTransfer.files[0]);
    });

    btnValidate.addEventListener('click', async () => {
        if (!selectedFile) return;

        errorAlert.classList.add('d-none');
        btnValidate.disabled = true;
        btnSpinner.classList.remove('d-none');
        btnValidateIcon.classList.add('d-none');

        try {
            const formData = new FormData();
            formData.append('File', selectedFile);
            formData.append('RunSchema', document.getElementById('chkSchema').checked);
            formData.append('RunSchematron', document.getElementById('chkSchematron').checked);
            formData.append('RunSignature', document.getElementById('chkSignature').checked);
            formData.append('GeneratePreview', document.getElementById('chkPreview').checked);

            const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
            const headers = tokenInput ? { 'RequestVerificationToken': tokenInput.value } : {};

            const res = await fetch('/api/validate', {
                method: 'POST',
                headers,
                body: formData
            });

            const data = await res.json();
            if (!res.ok) {
                throw new Error(data.error || 'Doğrulama sırasında bir hata oluştu.');
            }

            currentResponse = data;
            activeDocIndex = 0;
            renderResponse(data);
            liveAnnouncer.textContent = `Doğrulama tamamlandı. ${data.documents.length} belge analiz edildi.`;
        } catch (err) {
            errorAlert.textContent = err.message;
            errorAlert.classList.remove('d-none');
            errorAlert.focus();
            resultsContainer.classList.add('d-none');
        } finally {
            btnValidate.disabled = false;
            btnSpinner.classList.add('d-none');
            btnValidateIcon.classList.remove('d-none');
        }
    });

    function renderResponse(data) {
        resultsContainer.classList.remove('d-none');
        document.getElementById('processingTimeBadge').textContent = `${data.processingTimeMs} ms`;

        const envelopeCard = document.getElementById('envelopeCard');
        if (data.isEnvelope) {
            envelopeCard.classList.remove('d-none');
            document.getElementById('envelopeTitle').textContent = data.envelopeType || 'Zarf';

            const metaBox = document.getElementById('envelopeMeta');
            if (data.envelopeMetadata) {
                const m = data.envelopeMetadata;
                metaBox.innerHTML = `
                    <div><strong>Zarf ID:</strong> <span class="font-mono">${esc(m.instanceIdentifier || '-')}</span></div>
                    <div><strong>Gönderici VKN:</strong> <span class="font-mono">${esc(m.senderVkn || '-')}</span></div>
                    <div><strong>Alıcı VKN:</strong> <span class="font-mono">${esc(m.receiverVkn || '-')}</span></div>
                    <div><strong>Belge Sayısı:</strong> ${m.elementCount}</div>
                `;
            } else {
                metaBox.innerHTML = `<div>Toplam <strong>${data.documents.length}</strong> XML belgesi ayrıştırıldı.</div>`;
            }

            const envIssues = [...(data.envelopeSchemaIssues || []), ...(data.envelopeSchematronIssues || [])];
            const envIssuesBox = document.getElementById('envelopeIssuesBox');
            if (envIssues.length > 0) {
                envIssuesBox.classList.remove('d-none');
                envIssuesBox.innerHTML = `<div class="alert alert-warning py-2 mb-0 small d-flex align-items-center gap-2">${svgWarn}<span><strong>Zarf Uyarısı/Hatası (${envIssues.length}):</strong> ${esc(envIssues[0].message)}</span></div>`;
            } else {
                envIssuesBox.classList.add('d-none');
            }

            const list = document.getElementById('envelopeDocList');
            list.innerHTML = '';
            data.documents.forEach((doc, idx) => {
                const schemaOk = !doc.schemaExecuted || doc.schemaValid;
                const schOk = !doc.schematronExecuted || doc.schematronValid;
                const statusHtml = (schemaOk && schOk)
                    ? `<span class="status-pill status-pill-ok">${svgCheck}<span>Geçti</span></span>`
                    : `<span class="status-pill status-pill-err">${svgCross}<span>Hatalı</span></span>`;

                const item = document.createElement('div');
                item.className = `envelope-item ${idx === activeDocIndex ? 'active' : ''}`;
                item.innerHTML = `
                    <button type="button" class="btn btn-link text-start text-decoration-none text-reset p-0 flex-grow-1" data-doc-idx="${idx}">
                        <span class="fw-semibold font-mono">${esc(doc.fileName)}</span>
                        <span class="small text-muted ms-2">${esc(doc.documentType)}${doc.documentId ? ' · ' + esc(doc.documentId) : ''}</span>
                    </button>
                    <div class="d-flex align-items-center gap-2">
                        ${statusHtml}
                        <button type="button" class="btn btn-sm btn-outline-secondary" data-download-idx="${idx}">İndir</button>
                    </div>
                `;
                list.appendChild(item);
            });

            list.querySelectorAll('[data-doc-idx]').forEach(el => {
                el.addEventListener('click', () => {
                    activeDocIndex = parseInt(el.dataset.docIdx, 10);
                    renderResponse(currentResponse);
                });
            });
            list.querySelectorAll('[data-download-idx]').forEach(el => {
                el.addEventListener('click', (e) => {
                    e.stopPropagation();
                    const d = currentResponse.documents[parseInt(el.dataset.downloadIdx, 10)];
                    downloadXml(d.fileName, d.rawXml);
                });
            });
        } else {
            envelopeCard.classList.add('d-none');
        }

        if (data.documents.length > 0) {
            renderDocument(data.documents[activeDocIndex]);
        }
    }

    function renderDocument(doc) {
        document.getElementById('docTypeBadge').textContent = doc.documentType;
        document.getElementById('docFileName').textContent = doc.fileName;
        document.getElementById('btnDownloadCurrentXml').onclick = () => downloadXml(doc.fileName, doc.rawXml);

        setBadge('badgeSchemaCount', doc.schemaExecuted, doc.schemaValid, (doc.schemaIssues || []).length);
        setBadge('badgeSchematronCount', doc.schematronExecuted, doc.schematronValid, (doc.schematronIssues || []).length);

        const sigBadge = document.getElementById('badgeSignatureStatus');
        if (!doc.signatureExecuted) {
            sigBadge.className = 'tab-count bg-secondary-subtle text-secondary ms-1';
            sigBadge.textContent = 'Atlandı';
        } else if (!doc.signatureResult?.hasSignature) {
            sigBadge.className = 'tab-count bg-warning-subtle text-warning-emphasis ms-1';
            sigBadge.textContent = 'Yok';
        } else if (doc.signatureResult.isCryptographicallyValid) {
            sigBadge.className = 'tab-count bg-success-subtle text-success ms-1';
            sigBadge.textContent = 'Geçerli';
        } else {
            sigBadge.className = 'tab-count bg-danger-subtle text-danger ms-1';
            sigBadge.textContent = 'Geçersiz';
        }

        renderSummary(doc);
        renderIssuesTable('schemaIssuesContainer', doc.schemaExecuted, doc.schemaIssues, 'Şema (XSD)');
        renderIssuesTable('schematronIssuesContainer', doc.schematronExecuted, doc.schematronIssues, 'Şematron');
        renderSignature(doc.signatureExecuted, doc.signatureResult);
        renderXmlViewer(doc.rawXml, [...(doc.schemaIssues || []), ...(doc.schematronIssues || [])]);
        renderPreview(doc.previewHtml, doc.previewXsltSource);
    }

    function setBadge(id, executed, valid, count) {
        const el = document.getElementById(id);
        if (!executed) {
            el.className = 'tab-count bg-secondary-subtle text-secondary ms-1';
            el.textContent = '-';
        } else if (valid) {
            el.className = 'tab-count bg-success-subtle text-success ms-1';
            el.textContent = '0';
        } else {
            el.className = 'tab-count bg-danger-subtle text-danger ms-1';
            el.textContent = String(count);
        }
    }

    function renderSummary(doc) {
        const sigOk = doc.signatureExecuted && doc.signatureResult?.hasSignature && doc.signatureResult?.isCryptographicallyValid;
        const sigState = !doc.signatureExecuted ? 'skip' : !doc.signatureResult?.hasSignature ? 'warn' : sigOk ? 'pass' : 'fail';
        const sigText = !doc.signatureExecuted ? 'Atlandı' : !doc.signatureResult?.hasSignature ? 'İmza Yok' : sigOk ? 'Geçti' : 'Geçersiz';
        const sigSub = !doc.signatureExecuted ? 'Kontrol çalıştırılmadı' : !doc.signatureResult?.hasSignature ? 'Belgede XML imza bulunamadı' : sigOk ? 'Kriptografik bütünlük geçerli' : 'Kriptografik doğrulama başarısız';

        const cards = document.getElementById('summaryStatusCards');
        cards.innerHTML = `
            ${statusCard('Şema (XSD)', !doc.schemaExecuted ? 'skip' : doc.schemaValid ? 'pass' : 'fail',
                !doc.schemaExecuted ? 'Atlandı' : doc.schemaValid ? 'Geçti' : 'Başarısız',
                `${(doc.schemaIssues || []).length} bulgu`)}
            ${statusCard('Şematron (GİB)', !doc.schematronExecuted ? 'skip' : doc.schematronValid ? 'pass' : 'fail',
                !doc.schematronExecuted ? 'Atlandı' : doc.schematronValid ? 'Geçti' : 'Başarısız',
                `${(doc.schematronIssues || []).length} bulgu`)}
            ${statusCard('e-İmza / Mali Mühür', sigState, sigText, sigSub)}
        `;

        const metaTable = document.getElementById('summaryMetaTable');
        metaTable.innerHTML = `
            <div class="table-responsive">
                <table class="table table-sm table-bordered mb-0 small align-middle">
                    <tbody>
                        <tr>
                            <th class="w-25 bg-light">Belge No / ID</th>
                            <td class="font-mono">${esc(doc.documentId || '-')}</td>
                            <th class="w-25 bg-light">UUID (ETTN)</th>
                            <td class="font-mono">${esc(doc.uuid || '-')} ${copyBtn(doc.uuid)}</td>
                        </tr>
                        <tr>
                            <th class="bg-light">Senaryo (ProfileID)</th>
                            <td>${esc(doc.profileId || '-')}</td>
                            <th class="bg-light">Düzenleme Tarihi</th>
                            <td class="font-mono">${esc(doc.issueDate || '-')}</td>
                        </tr>
                        <tr>
                            <th class="bg-light">Gönderici</th>
                            <td>${esc(doc.senderName || '-')} <span class="font-mono text-muted">(${esc(doc.senderVkn || '-')})</span> ${copyBtn(doc.senderVkn)}</td>
                            <th class="bg-light">Alıcı</th>
                            <td>${esc(doc.receiverName || '-')} <span class="font-mono text-muted">(${esc(doc.receiverVkn || '-')})</span> ${copyBtn(doc.receiverVkn)}</td>
                        </tr>
                        <tr>
                            <th class="bg-light">Ödenecek Tutar</th>
                            <td colspan="3" class="fw-semibold font-mono">${esc(doc.payableAmount || '-')} ${esc(doc.currencyCode || '')}</td>
                        </tr>
                    </tbody>
                </table>
            </div>
        `;
        bindCopyButtons(metaTable);
    }

    function statusCard(title, state, label, sub) {
        const cls = state === 'pass' ? 'is-pass' : state === 'fail' ? 'is-fail' : state === 'warn' ? 'is-warn' : '';
        const icon = state === 'pass' ? svgCheck : state === 'fail' ? svgCross : state === 'warn' ? svgWarn : svgMinus;
        return `
            <div class="col-md-4">
                <div class="metric-card ${cls}">
                    <div class="metric-title">${esc(title)}</div>
                    <div class="metric-value">${icon}<span>${esc(label)}</span></div>
                    <div class="metric-sub">${esc(sub)}</div>
                </div>
            </div>
        `;
    }

    function renderIssuesTable(containerId, executed, issues, label) {
        const container = document.getElementById(containerId);
        if (!executed) {
            container.innerHTML = `<div class="alert alert-secondary mb-0">${label} kontrolü seçilmedi.</div>`;
            return;
        }
        if (!issues || issues.length === 0) {
            container.innerHTML = `<div class="alert alert-success mb-0 d-flex align-items-center gap-2">${svgCheck}<span>${label} doğrulaması hatasız tamamlandı.</span></div>`;
            return;
        }

        const rows = issues.map(i => `
            <tr>
                <td>
                    <span class="badge ${i.severity === 'Warning' ? 'bg-warning-subtle text-warning-emphasis border border-warning-subtle' : 'bg-danger-subtle text-danger border border-danger-subtle'}">
                        ${esc(i.severity === 'Warning' ? 'Uyarı' : 'Hata')}
                    </span>
                </td>
                <td>
                    ${i.lineNumber
                        ? `<button type="button" class="line-jump-btn" data-jump-line="${i.lineNumber}">Satır ${i.lineNumber}</button>`
                        : '<span class="text-muted">-</span>'}
                </td>
                <td class="small font-mono text-muted">${esc(i.ruleId || '-')}</td>
                <td>${esc(i.message)}</td>
            </tr>
        `).join('');

        container.innerHTML = `
            <div class="table-responsive">
                <table class="table table-sm table-hover align-middle mb-0">
                    <thead class="table-light">
                        <tr><th>Seviye</th><th>Konum</th><th>Kural</th><th>Açıklama</th></tr>
                    </thead>
                    <tbody>${rows}</tbody>
                </table>
            </div>
        `;

        container.querySelectorAll('[data-jump-line]').forEach(el => {
            el.addEventListener('click', () => jumpToXmlLine(parseInt(el.dataset.jumpLine, 10)));
        });
    }

    function renderSignature(executed, sig) {
        const container = document.getElementById('signatureContainer');
        if (!executed) {
            container.innerHTML = '<div class="alert alert-secondary mb-0">e-İmza kontrolü seçilmedi.</div>';
            return;
        }
        if (!sig || !sig.hasSignature) {
            container.innerHTML = `<div class="alert alert-warning mb-0 d-flex align-items-center gap-2">${svgWarn}<span>Belgede XML dijital imza bulunamadı.</span></div>`;
            return;
        }

        const cert = sig.certificate;
        const checksHtml = (sig.checks || []).map(c => `<li class="d-flex align-items-center gap-2 small mb-1">${svgCheck}<span>${esc(c)}</span></li>`).join('');
        const errsHtml = (sig.errors || []).map(e => `<li class="d-flex align-items-center gap-2 small text-danger mb-1">${svgCross}<span>${esc(e)}</span></li>`).join('');
        const warnsHtml = (sig.warnings || []).map(w => `<li class="d-flex align-items-center gap-2 small text-warning-emphasis mb-1">${svgWarn}<span>${esc(w)}</span></li>`).join('');

        container.innerHTML = `
            <ul class="list-unstyled mb-3">${checksHtml}${errsHtml}${warnsHtml}</ul>
            ${cert ? `
            <div class="table-responsive">
                <table class="table table-sm table-bordered small mb-0 align-middle">
                    <tbody>
                        <tr><th class="w-25 bg-light">İmza Sahibi (CN)</th><td>${esc(cert.commonName || '-')}</td></tr>
                        <tr><th class="bg-light">VKN / TCKN (Serial)</th><td class="font-mono">${esc(cert.serialOrTaxId || '-')} ${copyBtn(cert.serialOrTaxId)}</td></tr>
                        <tr><th class="bg-light">Kurum (O)</th><td>${esc(cert.organization || '-')}</td></tr>
                        <tr><th class="bg-light">Yayıncı (Issuer)</th><td>${esc(cert.issuerName || '-')}</td></tr>
                        <tr><th class="bg-light">Geçerlilik</th><td class="font-mono">${new Date(cert.notBefore).toLocaleDateString('tr-TR')} – ${new Date(cert.notAfter).toLocaleDateString('tr-TR')}</td></tr>
                        <tr><th class="bg-light">İmza Zamanı (XAdES)</th><td class="font-mono">${esc(sig.signingTime || '-')}</td></tr>
                        <tr><th class="bg-light">Thumbprint</th><td class="font-mono">${esc(cert.thumbprint || '-')} ${copyBtn(cert.thumbprint)}</td></tr>
                    </tbody>
                </table>
            </div>` : ''}
        `;
        bindCopyButtons(container);
    }

    function renderXmlViewer(rawXml, allIssues) {
        const viewer = document.getElementById('xmlViewer');
        if (!rawXml) {
            viewer.innerHTML = '<div class="p-3 text-muted">XML içeriği yok.</div>';
            return;
        }

        const issuesByLine = new Map();
        allIssues.forEach(i => {
            if (!i.lineNumber) return;
            if (!issuesByLine.has(i.lineNumber)) issuesByLine.set(i.lineNumber, []);
            issuesByLine.get(i.lineNumber).push(i);
        });

        const lines = rawXml.replace(/\r\n/g, '\n').split('\n');
        const frag = document.createDocumentFragment();

        lines.forEach((text, idx) => {
            const ln = idx + 1;
            const lineIssues = issuesByLine.get(ln);
            const row = document.createElement('div');
            row.id = `xml-line-${ln}`;
            row.className = 'xml-line';
            if (lineIssues) {
                const hasErr = lineIssues.some(i => i.severity !== 'Warning');
                row.classList.add(hasErr ? 'xml-line-error' : 'xml-line-warning');
            }
            row.innerHTML = `<span class="xml-ln">${ln}</span><span>${highlightXmlLine(text)}</span>`;
            frag.appendChild(row);

            if (lineIssues) {
                lineIssues.forEach(li => {
                    const note = document.createElement('div');
                    note.className = 'xml-issue-inline';
                    note.textContent = `[${li.source}] ${li.message}`;
                    frag.appendChild(note);
                });
            }
        });

        viewer.innerHTML = '';
        viewer.appendChild(frag);
    }

    function highlightXmlLine(line) {
        let escaped = esc(line);
        if (escaped.includes('&lt;!--')) {
            return `<span class="xml-comment">${escaped}</span>`;
        }
        return escaped.replace(/(&lt;\/?[A-Za-z0-9_:\-\.]+)([\s\S]*?)(\/?&gt;)/g, (_, openTag, attrs, closeTag) => {
            const coloredAttrs = attrs.replace(/([A-Za-z0-9_:\-\.]+)(=)(&quot;[^&]*&quot;)/g,
                '<span class="xml-attr">$1</span>$2<span class="xml-val">$3</span>');
            return `<span class="xml-tag">${openTag}</span>${coloredAttrs}<span class="xml-tag">${closeTag}</span>`;
        });
    }

    function jumpToXmlLine(lineNumber) {
        const tabTrigger = bootstrap.Tab.getOrCreateInstance(document.getElementById('xmlTabBtn'));
        tabTrigger.show();
        setTimeout(() => {
            document.querySelectorAll('.xml-line-highlight').forEach(e => e.classList.remove('xml-line-highlight'));
            const el = document.getElementById(`xml-line-${lineNumber}`);
            if (el) {
                el.classList.add('xml-line-highlight');
                el.scrollIntoView({ behavior: 'smooth', block: 'center' });
            }
        }, 150);
    }

    function renderPreview(html, xsltSource) {
        const frame = document.getElementById('previewFrame');
        const btnPrint = document.getElementById('btnPrintPreview');
        const sourceBadge = document.getElementById('previewSourceBadge');
        if (!html) {
            frame.srcdoc = '<p style="font-family:sans-serif;padding:24px;color:#475569;">HTML önizleme üretilemedi veya seçilmedi.</p>';
            btnPrint.classList.add('d-none');
            sourceBadge.classList.add('d-none');
            return;
        }
        if (xsltSource) {
            sourceBadge.textContent = `XSLT: ${xsltSource}`;
            sourceBadge.classList.remove('d-none');
        } else {
            sourceBadge.classList.add('d-none');
        }
        frame.srcdoc = html;
        btnPrint.classList.remove('d-none');
        btnPrint.onclick = () => {
            const w = window.open('', '_blank');
            w.document.write(html);
            w.document.close();
        };
    }

    function copyBtn(value) {
        if (!value) return '';
        return `<button type="button" class="copy-btn" data-copy-val="${esc(value)}" aria-label="Kopyala">Kopyala</button>`;
    }

    function bindCopyButtons(root) {
        root.querySelectorAll('[data-copy-val]').forEach(btn => {
            btn.addEventListener('click', async () => {
                try {
                    await navigator.clipboard.writeText(btn.dataset.copyVal);
                    const old = btn.textContent;
                    btn.textContent = 'Kopyalandı';
                    setTimeout(() => { btn.textContent = old; }, 1200);
                } catch { /* Clipboard unavailable */ }
            });
        });
    }

    document.getElementById('btnDownloadAll').addEventListener('click', () => {
        if (!currentResponse || !currentResponse.documents) return;
        currentResponse.documents.forEach(d => downloadXml(d.fileName, d.rawXml));
    });

    function downloadXml(fileName, content) {
        if (!content) return;
        const blob = new Blob([content], { type: 'application/xml;charset=utf-8' });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = fileName || 'belge.xml';
        document.body.appendChild(a);
        a.click();
        a.remove();
        URL.revokeObjectURL(url);
    }

    function esc(str) {
        return String(str)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }

    // Mode Switcher & Custom XML + XSLT Renderer
    const btnModeValidate = document.getElementById('btnModeValidate');
    const btnModeCustomXslt = document.getElementById('btnModeCustomXslt');
    const modeValidatePanel = document.getElementById('modeValidatePanel');
    const modeCustomXsltPanel = document.getElementById('modeCustomXsltPanel');

    function switchMode(isCustom) {
        btnModeValidate.classList.toggle('active', !isCustom);
        btnModeValidate.setAttribute('aria-selected', String(!isCustom));
        btnModeCustomXslt.classList.toggle('active', isCustom);
        btnModeCustomXslt.setAttribute('aria-selected', String(isCustom));
        modeValidatePanel.classList.toggle('d-none', isCustom);
        modeCustomXsltPanel.classList.toggle('d-none', !isCustom);
    }

    btnModeValidate.addEventListener('click', () => switchMode(false));
    btnModeCustomXslt.addEventListener('click', () => switchMode(true));

    const customXmlZone = document.getElementById('customXmlZone');
    const customXmlInput = document.getElementById('customXmlInput');
    const customXsltZone = document.getElementById('customXsltZone');
    const customXsltInput = document.getElementById('customXsltInput');
    const btnRenderCustomXslt = document.getElementById('btnRenderCustomXslt');
    const btnClearCustomXslt = document.getElementById('btnClearCustomXslt');
    const btnCustomSpinner = document.getElementById('btnCustomSpinner');
    const customXsltError = document.getElementById('customXsltError');
    const customXsltResultCard = document.getElementById('customXsltResultCard');

    let customXmlFile = null;
    let customXsltFile = null;
    let lastCustomHtml = null;

    function updateCustomButtons() {
        btnRenderCustomXslt.disabled = !(customXmlFile && customXsltFile);
        btnClearCustomXslt.classList.toggle('d-none', !(customXmlFile || customXsltFile));
    }

    function bindPairZone(zone, input, titleId, subId, defaultTitle, defaultSub, onSelect) {
        function handleFile(file) {
            onSelect(file);
            if (file) {
                zone.classList.add('has-file');
                document.getElementById(titleId).textContent = file.name;
                document.getElementById(subId).textContent = `${(file.size / 1024).toFixed(1)} KB`;
            } else {
                input.value = '';
                zone.classList.remove('has-file');
                document.getElementById(titleId).textContent = defaultTitle;
                document.getElementById(subId).innerHTML = defaultSub;
            }
            updateCustomButtons();
        }

        zone.addEventListener('click', () => input.click());
        zone.addEventListener('keydown', (e) => {
            if (e.key === 'Enter' || e.key === ' ') {
                e.preventDefault();
                input.click();
            }
        });
        input.addEventListener('change', (e) => {
            if (e.target.files.length > 0) handleFile(e.target.files[0]);
        });
        zone.addEventListener('dragover', (e) => {
            e.preventDefault();
            zone.classList.add('drag-over');
        });
        zone.addEventListener('dragleave', () => zone.classList.remove('drag-over'));
        zone.addEventListener('drop', (e) => {
            e.preventDefault();
            zone.classList.remove('drag-over');
            if (e.dataTransfer.files.length > 0) handleFile(e.dataTransfer.files[0]);
        });

        return () => handleFile(null);
    }

    const resetCustomXml = bindPairZone(
        customXmlZone, customXmlInput, 'customXmlTitle', 'customXmlSubtitle',
        '1. XML Belgesi Seçin', '<code>.xml</code> dosyası · Maksimum 50 MB',
        (f) => { customXmlFile = f; }
    );

    const resetCustomXslt = bindPairZone(
        customXsltZone, customXsltInput, 'customXsltTitle', 'customXsltSubtitle',
        '2. XSLT Şablonu Seçin', '<code>.xslt</code> veya <code>.xsl</code> · Maksimum 50 MB',
        (f) => { customXsltFile = f; }
    );

    btnClearCustomXslt.addEventListener('click', () => {
        resetCustomXml();
        resetCustomXslt();
        customXsltError.classList.add('d-none');
        customXsltResultCard.classList.add('d-none');
        lastCustomHtml = null;
    });

    btnRenderCustomXslt.addEventListener('click', async () => {
        if (!customXmlFile || !customXsltFile) return;

        customXsltError.classList.add('d-none');
        btnRenderCustomXslt.disabled = true;
        btnCustomSpinner.classList.remove('d-none');

        try {
            const formData = new FormData();
            formData.append('XmlFile', customXmlFile);
            formData.append('XsltFile', customXsltFile);

            const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
            const headers = tokenInput ? { 'RequestVerificationToken': tokenInput.value } : {};

            const res = await fetch('/api/render-xslt', {
                method: 'POST',
                headers,
                body: formData
            });

            const data = await res.json();
            if (!res.ok) {
                throw new Error(data.error || 'HTML dönüştürme sırasında bir hata oluştu.');
            }

            lastCustomHtml = data.html;
            document.getElementById('customResultFiles').textContent = `${data.xmlFileName} + ${data.xsltFileName}`;
            document.getElementById('customTimeBadge').textContent = `${data.processingTimeMs} ms`;
            document.getElementById('customPreviewFrame').srcdoc = data.html;
            customXsltResultCard.classList.remove('d-none');
            liveAnnouncer.textContent = 'HTML önizleme başarıyla oluşturuldu.';
        } catch (err) {
            customXsltError.textContent = err.message;
            customXsltError.classList.remove('d-none');
            customXsltError.focus();
            customXsltResultCard.classList.add('d-none');
        } finally {
            btnRenderCustomXslt.disabled = !(customXmlFile && customXsltFile);
            btnCustomSpinner.classList.add('d-none');
        }
    });

    document.getElementById('btnDownloadCustomHtml').addEventListener('click', () => {
        if (!lastCustomHtml) return;
        const blob = new Blob([lastCustomHtml], { type: 'text/html;charset=utf-8' });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = (customXmlFile ? customXmlFile.name.replace(/\.xml$/i, '') : 'belge') + '.html';
        document.body.appendChild(a);
        a.click();
        a.remove();
        URL.revokeObjectURL(url);
    });

    document.getElementById('btnPrintCustomHtml').addEventListener('click', () => {
        if (!lastCustomHtml) return;
        const w = window.open('', '_blank');
        w.document.write(lastCustomHtml);
        w.document.close();
    });
})();
