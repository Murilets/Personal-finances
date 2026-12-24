import { ComponentProps, ReactElement, useState } from 'react';
import { Platform, View } from 'react-native';
import { Menu } from 'react-native-paper';

export type AppMenuProps = Omit<ComponentProps<typeof Menu>, 'anchor'> & { anchor: ReactElement };

// Ao fechar, o Menu do Paper chama focus() no botão, e na web o navegador rola a página até
// ele. Se a escolha mudou o tamanho da lista (ex.: "Por página"), a página pulava para o final.
// Aqui o botão recebe o foco sem rolar; a navegação com Tab não usa focus() e não muda.
function keepScrollOnFocus(view: View | null) {
  if (Platform.OS !== 'web' || !view) return;
  const button = (view as unknown as HTMLElement).querySelector<HTMLElement>('button, [tabindex]');
  if (!button) return;
  button.focus = (options) => HTMLElement.prototype.focus.call(button, { ...options, preventScroll: true });
}

// Use no lugar do Menu do Paper. Montado fechado, o Menu do Paper executa a rotina de
// "fechar" e rouba o foco ao entrar na tela. Por isso ele só é montado na primeira abertura
// e depois continua montado, para animar o fechamento e devolver o foco ao botão.
export default function AppMenu({ visible, anchor, ...props }: AppMenuProps) {
  const [opened, setOpened] = useState(visible);
  if (visible && !opened) setOpened(true);

  const button = (
    <View ref={keepScrollOnFocus} collapsable={false}>
      {anchor}
    </View>
  );

  if (!visible && !opened) return button;

  return <Menu visible={visible} anchor={button} {...props} />;
}
