# MMOincr — Rétablissement horloge et craft

Source: contrats retrouvés dans les échanges et spécifications des 17–24 novembre 2026. La branche de référence du 16/11 ne contient pas les fichiers Unity ultérieurs. Ces scripts sont une **reconstruction compatible avec l'API documentée**, pas une copie exacte de la version locale. Les GUID de nouveaux scripts sont nouveaux ; ils ne remplacent pas automatiquement ceux de la copie locale.

## Comportements

- gameClock : journée fictive en 12 min réelles par défaut, pause Espace, vitesse F ×1/×2, TotalGameTime historique et TotalGameSeconds en double précision pour la forge. Le jour commence à 00:00 par défaut, modifiable via l'Inspector.
- recipeData et ingredientData : champs d'origine documentés, configuration ScriptableObject.
- craftSystem : recettes multiples, niveau, validation atomique des ingrédients même répétés, débit au démarrage, 20 XP (réglage le plus récent retrouvé, configurable) et produit à la fin, aucun second craft ni annulation. La progression suit exclusivement le temps fictif ; le manager doit rester actif lors de la navigation.
- inventorySystem : API précédente conservée ; consommation atomique et refus des quantités négatives ajoutés.
- clockHandler et recipeInventorySlotHandler : composants de présentation optionnels.

## Assets retrouvés

Les paramètres documentés de « Touiller l'Emmental » sont restaurés : 2 morceaux d'Emmental + 1 voile dans la main → 1 voile d'Espuma d'Emmental ; niveau 5, 5 000 secondes fictives, prix de base du résultat 1 000, isGatherable=false. L'icône d'origine et les paramètres précis des deux autres recettes n'ont pas été retrouvés : aucune recette fictive supplémentaire. Les ressources d'origine sont référencées par leurs GUID GitHub existants ; les nouveaux assets ont de nouveaux GUID.

## Raccordement Unity (non effectué sur cette branche)

1. Ajouter gameClock et craftSystem à des objets managers toujours actifs.
2. Assigner le GameClock, l'inventaire, l'XP et, si souhaité, la barre de progression.
3. Créer les Recipe ScriptableObjects et référencer les itemData locaux. Une durée de 360 secondes fictives correspond à 3 secondes réelles à vitesse ×1 avec le réglage de base.
4. Brancher chaque slot de recette via setupSlot(recipe, craftSystem) ; ou utiliser le champ recipeRef et le bouton startCraft() pour la recette provisoire.
5. Le clockHandler peut être relié aux labels TMP du HUD. Les boutons pause/vitesse peuvent appeler togglePause/toggleSpeed.
6. La scène existante et son ancien gatherSystem ne sont pas modifiés. Le câblage et la reprise de la récolte temporisée doivent être vérifiés sur la version Unity locale récente.

## Recette à exécuter dans Unity

- Horloge : 12 min/jour, passage minuit, pause/×2, navigation entre panneaux.
- Recette verrouillée et ressources insuffisantes : aucun débit.
- Ingrédients répétés et clics multiples : aucun stock négatif ni double démarrage.
- Craft en cours : débit initial unique, temps fictif, pause/×2 et changement d'onglet. À la fin : produit et XP une fois.
- Vérification des ScriptableObjects et références de scène. Aucune compilation ou recette Play Mode n'a été exécutée dans cet environnement (Unity non disponible).
