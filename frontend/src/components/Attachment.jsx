import './Attachment.css';
import { useEffect, useRef, useState } from 'react';
import { api } from '../api/client';

function sizeLabel(bytes) {
  return bytes < 1048576 ? Math.ceil(bytes / 1024) + ' КБ' : (bytes / 1048576).toFixed(1) + ' МБ';
}

function Preview({ blob, ...props }) {
  const image = useRef(null);
  useEffect(() => {
    const url = URL.createObjectURL(blob);
    image.current.src = url;
    return () => URL.revokeObjectURL(url);
  }, [blob]);
  return <img ref={image} {...props} />;
}

export function FilePicker({ file, onChange, imagesOnly, disabled, onError }) {
  const input = useRef(null);
  const accept = 'image/jpeg,image/png,image/gif,image/webp';
  const select = event => {
    const next = event.target.files[0];
    event.target.value = '';
    if (!next) return;
    const limit = imagesOnly || next.type.startsWith('image/') ? 25 : 100;
    if (!next.size || next.size > limit * 1024 * 1024) return onError(`Выберите непустой файл до ${limit} МБ`);
    if (imagesOnly && !accept.split(',').includes(next.type)) return onError('Выберите JPEG, PNG, GIF или WebP');
    onError('');
    onChange(next);
  };
  return (
    <div className={'picker' + (file ? ' picker-full' : '')}>
      <input hidden type="file" ref={input} accept={imagesOnly ? accept : undefined} onChange={select} />
      <button className="pick" type="button" disabled={disabled} onClick={() => input.current.click()}
        title={imagesOnly ? 'Фото до 25 МБ' : 'Файл до 100 МБ, фото до 25 МБ'} aria-label={imagesOnly ? 'Выбрать фото' : 'Прикрепить файл'}>
        {file?.type.startsWith('image/') ? <Preview blob={file} alt="" /> :
          <svg width="21" height="21" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" aria-hidden="true">
            <path d="M20 11 11 20a6 6 0 0 1-8-9l9-9a4.3 4.3 0 0 1 6 6l-9 9a2 2 0 0 1-3-3l8-8"/>
          </svg>}
        {imagesOnly && !file && 'Фото'}
      </button>
      {file && <>
        <span>{file.name}<small>{sizeLabel(file.size)}</small></span>
        <button type="button" className="pick" disabled={disabled} onClick={() => onChange(null)} aria-label="Убрать файл">×</button>
      </>}
    </div>
  );
}

export default function Attachment({ item, post = false }) {
  const file = item.attachment;
  const [blob, setBlob] = useState(null);
  const [error, setError] = useState(false);
  const [busy, setBusy] = useState(false);
  const target = useRef(null);
  const path = post ? '/posts/' + item.id + '/image' : '/messages/' + item.id + '/file';

  useEffect(() => {
    if (!file.imageType) return;
    const controller = new AbortController();
    const observer = new IntersectionObserver(entries => {
      if (!entries.some(entry => entry.isIntersecting)) return;
      observer.disconnect();
      api.get(path, {responseType:'blob', signal:controller.signal})
        .then(res => setBlob(res.data))
        .catch(() => { if (!controller.signal.aborted) setError(true); });
    });
    observer.observe(target.current);
    return () => { observer.disconnect(); controller.abort(); };
  }, [path, file.imageType]);

  async function download() {
    setBusy(true);
    setError(false);
    try {
      const data = blob || (await api.get(path, {responseType:'blob'})).data;
      if (file.imageType) setBlob(data);
      const link = document.createElement('a');
      link.href = URL.createObjectURL(data);
      link.download = file.name;
      link.click();
      setTimeout(() => URL.revokeObjectURL(link.href), 30000);
    } catch { setError(true); }
    finally { setBusy(false); }
  }

  return <div className="attachment" ref={target}>
    {file.imageType && !error && (blob
      ? <Preview blob={blob} className={post ? 'post-card__image' : 'chat-photo'} alt={file.name} />
      : <div className="photo-loading">Загрузка фото…</div>)}
    {(!post || error) && <button type="button" disabled={busy} onClick={download}>
      <b>↓</b><span>{file.name}<small>{error ? 'Ошибка · Повторить' : busy ? 'Загрузка…' : sizeLabel(file.size) + ' · Скачать'}</small></span>
    </button>}
  </div>;
}
