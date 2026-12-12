import check from '@/shared/assets/icons/check.svg';
import chevronDown from '@/shared/assets/icons/chevron-down.svg';
import eye from '@/shared/assets/icons/eye.svg';
import eyeOff from '@/shared/assets/icons/eye-off.svg';
import lock from '@/shared/assets/icons/lock.svg';
import mail from '@/shared/assets/icons/mail.svg';
import send from '@/shared/assets/icons/send.svg';
import user from '@/shared/assets/icons/user.svg';
import styles from './Icon.module.css';

const icons = {
  check: { src: check, size: 24 },
  'chevron-down': { src: chevronDown, size: 20 },
  eye: { src: eye, size: 24 },
  'eye-off': { src: eyeOff, size: 24 },
  lock: { src: lock, size: 24 },
  mail: { src: mail, size: 24 },
  send: { src: send, size: 28 },
  user: { src: user, size: 24 },
};

type IconProps = {
  name: keyof typeof icons;
  className?: string;
};

export function Icon({ name, className }: IconProps) {
  const { src, size } = icons[name];

  return (
    <img
      alt=""
      className={[styles.icon, className].filter(Boolean).join(' ')}
      src={src}
      width={size}
      height={size}
    />
  );
}
